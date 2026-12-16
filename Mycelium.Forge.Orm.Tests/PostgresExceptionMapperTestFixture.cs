// ------------------------------------------------------------------------------------------------
// <copyright file="PostgresExceptionMapperTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Orm.Tests
{
    using ErrorOr;

    using Npgsql;

    using NUnit.Framework;

    [TestFixture]
    public class PostgresExceptionMapperTestFixture
    {
        [Test]
        public void VerifyToError()
        {
            Assert.That(() => PostgresExceptionMapper.ToError(null, "Package"), Throws.TypeOf<ArgumentNullException>());

            var uniqueViolationWithConstraint = new PostgresException("duplicate key value violates unique constraint", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation, constraintName: "uq_namespace_short_name");
            var conflictWithConstraintError = PostgresExceptionMapper.ToError(uniqueViolationWithConstraint, "Package");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(conflictWithConstraintError.Type, Is.EqualTo(ErrorType.Conflict));
                Assert.That(conflictWithConstraintError.Code, Is.EqualTo("Package.Conflict"));
                Assert.That(conflictWithConstraintError.Description, Is.EqualTo("The Package conflicts with an existing record."));
                Assert.That(conflictWithConstraintError.Metadata, Is.Not.Null);
                Assert.That(conflictWithConstraintError.Metadata[PostgresExceptionMapper.ConstraintNameMetadataKey], Is.EqualTo("uq_namespace_short_name"));
            }

            var uniqueViolationWithoutConstraint = new PostgresException("duplicate key value violates unique constraint", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation);
            var conflictWithoutConstraintError = PostgresExceptionMapper.ToError(uniqueViolationWithoutConstraint, "Tag");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(conflictWithoutConstraintError.Type, Is.EqualTo(ErrorType.Conflict));
                Assert.That(conflictWithoutConstraintError.Code, Is.EqualTo("Tag.Conflict"));
                Assert.That(conflictWithoutConstraintError.Description, Is.EqualTo("The Tag conflicts with an existing record."));
                Assert.That(conflictWithoutConstraintError.Metadata, Is.Empty);
            }

            var uniqueViolationWithWhitespaceConstraint = new PostgresException("duplicate key value violates unique constraint", "ERROR", "ERROR", PostgresErrorCodes.UniqueViolation, constraintName: "   ");
            var conflictWithWhitespaceConstraintError = PostgresExceptionMapper.ToError(uniqueViolationWithWhitespaceConstraint, "Tag");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(conflictWithWhitespaceConstraintError.Type, Is.EqualTo(ErrorType.Conflict));
                Assert.That(conflictWithWhitespaceConstraintError.Code, Is.EqualTo("Tag.Conflict"));
                Assert.That(conflictWithWhitespaceConstraintError.Description, Is.EqualTo("The Tag conflicts with an existing record."));
                Assert.That(conflictWithWhitespaceConstraintError.Metadata, Is.Empty);
            }

            var foreignKeyViolation = new PostgresException("insert or update on table violates foreign key constraint", "ERROR", "ERROR", PostgresErrorCodes.ForeignKeyViolation);
            var failureError = PostgresExceptionMapper.ToError(foreignKeyViolation, "Package");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failureError.Type, Is.EqualTo(ErrorType.Failure));
                Assert.That(failureError.Description, Is.EqualTo(foreignKeyViolation.Message));
                Assert.That(failureError.Metadata, Is.Null);
            }
        }
    }
}
