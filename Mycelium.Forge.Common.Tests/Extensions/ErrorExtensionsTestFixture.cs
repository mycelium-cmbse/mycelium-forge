// ------------------------------------------------------------------------------------------------
// <copyright file="ErrorExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Tests.Extensions
{
    using System.Collections.Generic;

    using ErrorOr;

    using Mycelium.Forge.Common.Extensions;

    [TestFixture]
    public class ErrorExtensionsTestFixture
    {
        [Test]
        public void VerifyToJoinedDescriptions()
        {
            List<Error>? nullErrors = null;

            List<Error> multipleErrors =
            [
                Error.Failure(description: "First failure"),
                Error.Validation(description: "Second failure")
            ];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullErrors.ToJoinedDescriptions(), Is.Empty);
                Assert.That(new List<Error>().ToJoinedDescriptions(), Is.Empty);
                Assert.That(multipleErrors.ToJoinedDescriptions(), Is.EqualTo("First failure, Second failure"));
            }
        }

        [Test]
        public void VerifyCollectErrors()
        {
            ErrorOr<string> primarySuccess = "ok";
            ErrorOr<int> secondarySuccess = 42;
            var primaryFailureError = Error.Failure(description: "Primary failed");
            var secondaryValidationError = Error.Validation(description: "Secondary failed");
            ErrorOr<string> primaryFailure = primaryFailureError;
            ErrorOr<int> secondaryFailure = secondaryValidationError;

            // Case 1: Successful results yield an empty list without collecting sentinel entries
            var noErrors = primarySuccess.CollectErrors(secondarySuccess);
            Assert.That(noErrors, Is.Empty);

            // Case 2: Only primary failed
            var onlyPrimaryFailed = primaryFailure.CollectErrors(secondarySuccess);
            Assert.That(onlyPrimaryFailed, Is.EqualTo((Error[])[primaryFailureError]));

            // Case 3: Only secondary failed
            var onlySecondaryFailed = primarySuccess.CollectErrors(secondaryFailure);
            Assert.That(onlySecondaryFailed, Is.EqualTo((Error[])[secondaryValidationError]));

            // Case 4: Multiple failed results of different types preserve error order
            var bothFailed = primaryFailure.CollectErrors(secondaryFailure);
            Assert.That(bothFailed, Is.EqualTo((Error[])[primaryFailureError, secondaryValidationError]));

            // Case 5: Null primary, null others array, and null entries in others are ignored safely
            IErrorOr? nullResult = null;
            var nullPrimaryWithFailure = nullResult!.CollectErrors(null!, secondaryFailure);
            var validWithNullOthers = primaryFailure.CollectErrors(null!);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullPrimaryWithFailure, Is.EqualTo((Error[])[secondaryValidationError]));
                Assert.That(validWithNullOthers, Is.EqualTo((Error[])[primaryFailureError]));
            }
        }
    }
}
