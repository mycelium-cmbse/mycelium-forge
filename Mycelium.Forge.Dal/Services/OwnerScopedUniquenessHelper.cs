// ------------------------------------------------------------------------------------------------
// <copyright file="OwnerScopedUniquenessHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Services
{
    using System.Collections.Immutable;

    using ErrorOr;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Extensions;
    using Mycelium.Forge.Dal.DatabaseSource;
    using Mycelium.Forge.Orm;
    using Mycelium.Forge.Orm.Filters;

    using Npgsql;

    using NpgsqlTypes;

    /// <summary>
    /// Provides batch-safe owner-scoped uniqueness validation using deterministic transaction-scoped advisory locks and
    /// conflict queries.
    /// </summary>
    public static class OwnerScopedUniquenessHelper
    {
        /// <summary>
        /// Acquires transaction-scoped advisory locks in deterministic order and verifies that no duplicate values exist for
        /// the specified rule within the same owning parent, across both the batch and persisted database rows.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <typeparam name="TValue">The type of the property value to check for uniqueness.</typeparam>
        /// <param name="databaseSource">The <see cref="IDatabaseSource" /> used to acquire transaction-scoped advisory locks.</param>
        /// <param name="dao">The <see cref="IDao{T}" /> used to query persisted records for conflicts.</param>
        /// <param name="transaction">The current <see cref="NpgsqlTransaction" /> to the database.</param>
        /// <param name="items">The pairs of existing persisted instances (or <see langword="null" /> for creates) and target DTOs.</param>
        /// <param name="rule">The <see cref="OwnerScopedUniquenessRule{T, TValue}" /> defining the owner and unique property.</param>
        /// <param name="token">The <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether all values are unique within their owners.</returns>
        public static async Task<ErrorOr<Success>> EnsureUniqueForOwnerAsync<T, TValue>(IDatabaseSource databaseSource, IDao<T> dao, NpgsqlTransaction transaction, IReadOnlyList<(T Existing, T Dto)> items, OwnerScopedUniquenessRule<T, TValue> rule, CancellationToken token) where T : class, IThing
        {
            if (items.Count == 0)
            {
                return Result.Success;
            }

            var context = UniquenessContext.Create<T>(rule.OwnerPropertyName, rule.PropertyName);
            var pendingChecksResult = CollectPendingChecks(items, rule, context);

            if (pendingChecksResult.IsError)
            {
                return pendingChecksResult.Errors;
            }

            if (pendingChecksResult.Value.Count == 0)
            {
                return Result.Success;
            }

            var updatedIds = items.Where(item => item.Existing != null).Select(item => item.Dto.Id).ToHashSet();

            foreach (var check in pendingChecksResult.Value)
            {
                var verifyResult = await VerifyNotPersistedAsync(databaseSource, dao, transaction, context, check, updatedIds, token);

                if (verifyResult.IsError)
                {
                    return verifyResult.Errors;
                }
            }

            return Result.Success;
        }

        /// <summary>
        /// Validates intra-batch uniqueness and collects the deterministically ordered database uniqueness checks required for
        /// the batch.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <typeparam name="TValue">The type of the property value to check for uniqueness.</typeparam>
        /// <param name="items">The pairs of existing persisted instances (or <see langword="null" /> for creates) and target DTOs.</param>
        /// <param name="rule">The <see cref="OwnerScopedUniquenessRule{T, TValue}" /> defining the owner and unique property.</param>
        /// <param name="context">The derived SQL and conflict metadata context.</param>
        /// <returns>
        /// An <see cref="ErrorOr{TValue}" /> containing the ordered list of pending checks, or a conflict error if duplicates
        /// exist within the batch.
        /// </returns>
        private static ErrorOr<List<PendingCheck>> CollectPendingChecks<T, TValue>(IReadOnlyList<(T Existing, T Dto)> items, OwnerScopedUniquenessRule<T, TValue> rule, UniquenessContext context) where T : class, IThing
        {
            HashSet<(Guid OwnerId, string Value)> seenKeys = [];
            List<PendingCheck> pendingChecks = [];

            foreach (var (existing, dto) in items)
            {
                var ownerId = rule.OwnerSelector.Invoke(dto);
                var stringValue = ServiceHelper.ConvertToJsonString(rule.ValueSelector.Invoke(dto));

                if (!ownerId.HasValue || stringValue == null)
                {
                    continue;
                }

                if (!seenKeys.Add((ownerId.Value, stringValue)))
                {
                    return CreateConflictError(context, stringValue);
                }

                if (IsUnchanged(existing, ownerId.Value, stringValue, rule))
                {
                    continue;
                }

                pendingChecks.Add(new PendingCheck(ownerId.Value, stringValue, existing != null ? dto.Id : null));
            }

            return pendingChecks.OrderBy(check => check.OwnerId).ThenBy(check => check.Value, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Determines whether an updated entity retains the same owner and property value as its existing persisted state.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <typeparam name="TValue">The type of the property value being compared.</typeparam>
        /// <param name="existing">The currently persisted instance, or <see langword="null" /> for creates.</param>
        /// <param name="ownerId">The target owning parent identifier.</param>
        /// <param name="value">The target stringified property value.</param>
        /// <param name="rule">The <see cref="OwnerScopedUniquenessRule{T, TValue}" /> providing owner and value selectors.</param>
        /// <returns>
        /// <see langword="true" /> if <paramref name="existing" /> is present and neither owner nor value changed;
        /// otherwise, <see langword="false" />.
        /// </returns>
        private static bool IsUnchanged<T, TValue>(T existing, Guid ownerId, string value, OwnerScopedUniquenessRule<T, TValue> rule) where T : class, IThing
        {
            return existing != null && rule.OwnerSelector.Invoke(existing) == ownerId && string.Equals(ServiceHelper.ConvertToJsonString(rule.ValueSelector.Invoke(existing)), value, StringComparison.Ordinal);
        }

        /// <summary>
        /// Acquires the advisory lock and verifies that no conflicting persisted row exists for the specified check.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <param name="databaseSource">The <see cref="IDatabaseSource" /> used to acquire transaction-scoped advisory locks.</param>
        /// <param name="dao">The <see cref="IDao{T}" /> used to query persisted records for conflicts.</param>
        /// <param name="transaction">The current <see cref="NpgsqlTransaction" /> to the database.</param>
        /// <param name="context">The derived SQL and conflict metadata context.</param>
        /// <param name="check">The pending uniqueness check specifying owner, value, and optional exclusion identifier.</param>
        /// <param name="updatedIds">The identifiers of entities being updated within the current batch.</param>
        /// <param name="token">The <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether no persisted conflict exists.</returns>
        private static async Task<ErrorOr<Success>> VerifyNotPersistedAsync<T>(IDatabaseSource databaseSource, IDao<T> dao, NpgsqlTransaction transaction, UniquenessContext context, PendingCheck check, HashSet<Guid> updatedIds, CancellationToken token) where T : class, IThing
        {
            await databaseSource.AcquireAdvisoryLockAsync(transaction, context.LockCategory, $"{check.OwnerId}:{check.Value}", token);

            var filter = BuildConflictFilter(context, check);
            var existingResult = await dao.ReadAsync(transaction, token, filter: filter);

            if (existingResult.IsError)
            {
                return existingResult.Errors;
            }

            if (HasConflictingRow(existingResult.Value, updatedIds))
            {
                return CreateConflictError(context, check.Value);
            }

            return Result.Success;
        }

        /// <summary>
        /// Builds the <see cref="SqlFilter" /> used to query persisted entities matching the specified check.
        /// </summary>
        /// <param name="context">The derived SQL and conflict metadata context.</param>
        /// <param name="check">The pending uniqueness check specifying owner, value, and optional exclusion identifier.</param>
        /// <returns>The configured <see cref="SqlFilter" />.</returns>
        private static SqlFilter BuildConflictFilter(UniquenessContext context, PendingCheck check)
        {
            var filter = new SqlFilter();
            filter.Where($"{context.SqlTableName}.{context.OwnerColumn} = @ownerId AND thing.data->>'{context.JsonKey}' = @value");
            filter.AddParameter("@ownerId", NpgsqlDbType.Uuid, check.OwnerId);
            filter.AddParameter("@value", NpgsqlDbType.Text, check.Value);

            if (check.ExcludeId.HasValue)
            {
                filter.Where($"{context.SqlTableName}.id <> @excludeId");
                filter.AddParameter("@excludeId", NpgsqlDbType.Uuid, check.ExcludeId.Value);
            }

            return filter;
        }

        /// <summary>
        /// Determines whether any persisted row returned by a uniqueness query represents a conflict outside the current
        /// update batch.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <param name="existingRows">The persisted rows matching the target owner and value.</param>
        /// <param name="updatedIds">The identifiers of entities being updated within the current batch.</param>
        /// <returns>
        /// <see langword="true" /> if at least one matching row is not being updated in the current batch; otherwise,
        /// <see langword="false" />.
        /// </returns>
        private static bool HasConflictingRow<T>(ImmutableList<T> existingRows, HashSet<Guid> updatedIds) where T : class, IThing
        {
            return updatedIds.Count == 0 ? existingRows.Count > 0 : existingRows.Exists(row => !updatedIds.Contains(row.Id));
        }

        /// <summary>
        /// Creates a standardized <see cref="ErrorType.Conflict" /> error for an owner-scoped uniqueness violation.
        /// </summary>
        /// <param name="context">The derived SQL and conflict metadata context.</param>
        /// <param name="value">The conflicting property value.</param>
        /// <returns>The constructed conflict <see cref="Error" />.</returns>
        private static Error CreateConflictError(UniquenessContext context, string value)
        {
            return Error.Conflict(context.ConflictCode, $"{context.ClassKind} with {context.PropertyName} '{value}' already exists for this owner.");
        }

        /// <summary>
        /// Encapsulates derived SQL column, lock, and conflict metadata for an owner-scoped uniqueness rule.
        /// </summary>
        /// <param name="ClassKind">The discriminator class kind name of the entity.</param>
        /// <param name="SqlTableName">The snake_case SQL table name of the entity.</param>
        /// <param name="OwnerColumn">The snake_case SQL column name of the owner foreign key.</param>
        /// <param name="JsonKey">The camelCase JSON property key stored in <c>thing.data</c>.</param>
        /// <param name="LockCategory">The advisory lock category identifier.</param>
        /// <param name="ConflictCode">The conflict error code.</param>
        /// <param name="PropertyName">The unique property name.</param>
        private sealed record UniquenessContext(string ClassKind, string SqlTableName, string OwnerColumn, string JsonKey, string LockCategory, string ConflictCode, string PropertyName)
        {
            /// <summary>
            /// Creates a <see cref="UniquenessContext" /> for entity type <typeparamref name="T" /> and the specified rule properties.
            /// </summary>
            /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
            /// <param name="ownerPropertyName">The name of the owner reference property.</param>
            /// <param name="propertyName">The name of the unique value property.</param>
            /// <returns>The constructed <see cref="UniquenessContext" />.</returns>
            public static UniquenessContext Create<T>(string ownerPropertyName, string propertyName) where T : class, IThing
            {
                var classKind = ServiceHelper.GetClassKind<T>();
                var sqlTableName = classKind.ToSnakeCase();
                var ownerColumn = ownerPropertyName.ToSnakeCase();
                var jsonKey = propertyName.ToLowerCaseFirst();
                var lockCategory = $"{sqlTableName}-{propertyName.ToSnakeCase()}";
                var conflictCode = $"{classKind}.{propertyName}Conflict";

                return new UniquenessContext(classKind, sqlTableName, ownerColumn, jsonKey, lockCategory, conflictCode, propertyName);
            }
        }

        /// <summary>
        /// Represents a single database uniqueness check required for a batch item.
        /// </summary>
        /// <param name="OwnerId">The owning parent identifier.</param>
        /// <param name="Value">The stringified property value.</param>
        /// <param name="ExcludeId">An optional entity identifier to exclude when checking updates.</param>
        private readonly record struct PendingCheck(Guid OwnerId, string Value, Guid? ExcludeId);
    }
}
