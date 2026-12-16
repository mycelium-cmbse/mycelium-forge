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

            var classKind = ServiceHelper.GetClassKind<T>();
            var pendingChecksResult = CollectPendingChecks(items, rule, classKind);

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
                var verifyResult = await VerifyNotPersistedAsync(databaseSource, dao, transaction, rule, classKind, check, updatedIds, token);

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
        /// <param name="classKind">The discriminator class kind name of <typeparamref name="T" />.</param>
        /// <returns>
        /// An <see cref="ErrorOr{TValue}" /> containing the ordered list of pending checks, or a conflict error if duplicates
        /// exist within the batch.
        /// </returns>
        private static ErrorOr<List<PendingCheck>> CollectPendingChecks<T, TValue>(IReadOnlyList<(T Existing, T Dto)> items, OwnerScopedUniquenessRule<T, TValue> rule, string classKind) where T : class, IThing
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
                    return CreateConflictError(classKind, rule.PropertyName, stringValue);
                }

                pendingChecks.Add(new PendingCheck(ownerId.Value, stringValue, existing != null ? dto.Id : null));
            }

            return pendingChecks.OrderBy(check => check.OwnerId).ThenBy(check => check.Value, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Acquires the advisory lock and verifies that no conflicting persisted row exists for the specified check.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <typeparam name="TValue">The type of the property value to check for uniqueness.</typeparam>
        /// <param name="databaseSource">The <see cref="IDatabaseSource" /> used to acquire transaction-scoped advisory locks.</param>
        /// <param name="dao">The <see cref="IDao{T}" /> used to query persisted record identifiers for conflicts.</param>
        /// <param name="transaction">The current <see cref="NpgsqlTransaction" /> to the database.</param>
        /// <param name="rule">The <see cref="OwnerScopedUniquenessRule{T, TValue}" /> defining SQL and lock metadata.</param>
        /// <param name="classKind">The discriminator class kind name of <typeparamref name="T" />.</param>
        /// <param name="check">The pending uniqueness check specifying owner, value, and optional exclusion identifier.</param>
        /// <param name="updatedIds">The identifiers of entities being updated within the current batch.</param>
        /// <param name="token">The <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether no persisted conflict exists.</returns>
        private static async Task<ErrorOr<Success>> VerifyNotPersistedAsync<T, TValue>(IDatabaseSource databaseSource, IDao<T> dao, NpgsqlTransaction transaction, OwnerScopedUniquenessRule<T, TValue> rule, string classKind, PendingCheck check, HashSet<Guid> updatedIds, CancellationToken token) where T : class, IThing
        {
            var filter = BuildConflictFilter(rule, classKind, check);

            try
            {
                await databaseSource.AcquireAdvisoryLockAsync(transaction, rule.LockCategory, $"{check.OwnerId}:{check.Value}", token);
                var existingIds = await dao.ReadIdentifiersAsync(transaction, token, filter);

                if (HasConflictingRow(existingIds, updatedIds))
                {
                    return CreateConflictError(classKind, rule.PropertyName, check.Value);
                }

                return Result.Success;
            }
            catch (Exception exception)
            {
                return Error.Failure(description: exception.Message);
            }
        }

        /// <summary>
        /// Builds the <see cref="SqlFilter" /> used to query persisted entities matching the specified check.
        /// </summary>
        /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
        /// <typeparam name="TValue">The type of the property value being filtered.</typeparam>
        /// <param name="rule">The <see cref="OwnerScopedUniquenessRule{T, TValue}" /> defining SQL table and column metadata.</param>
        /// <param name="classKind">The discriminator class kind name of <typeparamref name="T" />.</param>
        /// <param name="check">The pending uniqueness check specifying owner, value, and optional exclusion identifier.</param>
        /// <returns>The configured <see cref="SqlFilter" />.</returns>
        private static SqlFilter BuildConflictFilter<T, TValue>(OwnerScopedUniquenessRule<T, TValue> rule, string classKind, PendingCheck check) where T : class, IThing
        {
            var jsonKey = rule.PropertyName.ToLowerCaseFirst();
            var filter = new SqlFilter();
            filter.Where($"thing.class_kind = '{classKind}' AND {rule.SqlTableName}.{rule.OwnerColumn} = @ownerId AND thing.data->>'{jsonKey}' = @value");
            filter.AddParameter("@ownerId", NpgsqlDbType.Uuid, check.OwnerId);
            filter.AddParameter("@value", NpgsqlDbType.Text, check.Value);

            if (check.ExcludeId.HasValue)
            {
                filter.Where($"{rule.SqlTableName}.id <> @excludeId");
                filter.AddParameter("@excludeId", NpgsqlDbType.Uuid, check.ExcludeId.Value);
            }

            return filter;
        }

        /// <summary>
        /// Determines whether any persisted identifier returned by a uniqueness query represents a conflict outside the current
        /// update batch.
        /// </summary>
        /// <param name="existingIds">The persisted entity identifiers matching the target owner and value.</param>
        /// <param name="updatedIds">The identifiers of entities being updated within the current batch.</param>
        /// <returns>
        /// <see langword="true" /> if at least one matching row is not being updated in the current batch; otherwise,
        /// <see langword="false" />.
        /// </returns>
        private static bool HasConflictingRow(List<Guid> existingIds, HashSet<Guid> updatedIds)
        {
            return updatedIds.Count == 0 ? existingIds.Count > 0 : existingIds.Exists(id => !updatedIds.Contains(id));
        }

        /// <summary>
        /// Creates a standardized <see cref="ErrorType.Conflict" /> error for an owner-scoped uniqueness violation.
        /// </summary>
        /// <param name="classKind">The discriminator class kind name of the entity.</param>
        /// <param name="propertyName">The name of the unique property.</param>
        /// <param name="value">The conflicting property value.</param>
        /// <returns>The constructed conflict <see cref="Error" />.</returns>
        private static Error CreateConflictError(string classKind, string propertyName, string value)
        {
            return Error.Conflict($"{classKind}.{propertyName}Conflict", $"{classKind} with {propertyName} '{value}' already exists for this owner.");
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
