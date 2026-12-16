// ------------------------------------------------------------------------------------------------
// <copyright file="PostgresExceptionMapper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Orm
{
    using ErrorOr;

    using Npgsql;

    /// <summary>
    /// Maps <see cref="PostgresException" /> database errors into domain-level <see cref="Error" /> values.
    /// </summary>
    public static class PostgresExceptionMapper
    {
        /// <summary>
        /// The <see cref="Error.Metadata" /> key storing the violating PostgreSQL constraint or unique index name.
        /// </summary>
        public const string ConstraintNameMetadataKey = "constraintName";

        /// <summary>
        /// Converts a <see cref="PostgresException" /> into a corresponding <see cref="Error" />.
        /// </summary>
        /// <param name="exception">The <see cref="PostgresException" /> thrown by PostgreSQL.</param>
        /// <param name="entityName">The domain entity name associated with the database operation.</param>
        /// <returns>
        /// A mapped <see cref="Error" /> (e.g., <see cref="ErrorType.Conflict" /> for unique violations, or
        /// <see cref="ErrorType.Failure" /> otherwise).
        /// </returns>
        public static Error ToError(PostgresException exception, string entityName)
        {
            ArgumentNullException.ThrowIfNull(exception);

            // TODO (#230): Once feat/GH230-implement-tags merges, remove redundant TagService pre-write duplicate checks (AreValid/BeforeCreate/BeforeUpdate) and NameLockCategory advisory lock, now enforced by uq_tag_name + PostgresExceptionMapper.
            return exception.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => Error.Conflict($"{entityName}.Conflict", $"The {entityName} conflicts with an existing record.", BuildConstraintMetadata(exception.ConstraintName)),
                _ => Error.Failure(description: exception.Message)
            };
        }

        /// <summary>
        /// Builds the <see cref="Error.Metadata" /> dictionary for a PostgreSQL constraint violation.
        /// </summary>
        /// <param name="constraintName">The PostgreSQL constraint or unique index name, if reported.</param>
        /// <returns>
        /// A metadata dictionary containing <see cref="ConstraintNameMetadataKey" /> when <paramref name="constraintName" /> is
        /// provided; otherwise, <see langword="null" />.
        /// </returns>
        private static Dictionary<string, object> BuildConstraintMetadata(string constraintName)
        {
            return string.IsNullOrWhiteSpace(constraintName)
                ? null
                : new Dictionary<string, object>
                {
                    { ConstraintNameMetadataKey, constraintName }
                };
        }
    }
}
