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
        /// Converts a <see cref="PostgresException" /> into a corresponding <see cref="Error" />.
        /// </summary>
        /// <param name="exception">The <see cref="PostgresException" /> thrown by PostgreSQL.</param>
        /// <param name="entityName">The domain entity name associated with the database operation.</param>
        /// <returns>A mapped <see cref="Error" /> (e.g., <see cref="ErrorType.Conflict" /> for unique violations, or <see cref="ErrorType.Failure" /> otherwise).</returns>
        public static Error ToError(PostgresException exception, string entityName)
        {
            ArgumentNullException.ThrowIfNull(exception);

            return exception.SqlState switch
            {
                PostgresErrorCodes.UniqueViolation => Error.Conflict(BuildConflictCode(entityName, exception.ConstraintName), BuildUniqueViolationDescription(entityName, exception.ConstraintName)),
                _ => Error.Failure(description: exception.Message)
            };
        }

        /// <summary>
        /// Builds the conflict error code for a PostgreSQL unique violation.
        /// </summary>
        /// <param name="entityName">The domain entity name associated with the database operation.</param>
        /// <param name="constraintName">The PostgreSQL constraint or unique index name, if reported.</param>
        /// <returns>The formatted conflict error code.</returns>
        private static string BuildConflictCode(string entityName, string constraintName)
        {
            return string.IsNullOrWhiteSpace(constraintName) ? $"{entityName}.Conflict" : $"{entityName}.{constraintName}";
        }

        /// <summary>
        /// Builds a human-readable conflict description for a PostgreSQL unique violation.
        /// </summary>
        /// <param name="entityName">The domain entity name associated with the database operation.</param>
        /// <param name="constraintName">The PostgreSQL constraint or unique index name, if reported.</param>
        /// <returns>The formatted conflict error description.</returns>
        private static string BuildUniqueViolationDescription(string entityName, string constraintName)
        {
            return string.IsNullOrWhiteSpace(constraintName) ? $"A conflicting {entityName} already exists." : $"A conflicting {entityName} already exists (constraint '{constraintName}').";
        }
    }
}
