// ------------------------------------------------------------------------------------------------
// <copyright file="HttpResponseMessageExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using System;
    using System.Net;
    using System.Net.Http;

    using ErrorOr;

    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class HttpResponseMessageExtensionsTestFixture
    {
        [Test]
        public void VerifyToErrorOr()
        {
            using var okResponse = new HttpResponseMessage(HttpStatusCode.OK);
            using var badRequestResponse = new HttpResponseMessage(HttpStatusCode.BadRequest);
            using var unprocessableEntityResponse = new HttpResponseMessage(HttpStatusCode.UnprocessableEntity);
            using var unauthorizedResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);
            using var forbiddenResponse = new HttpResponseMessage(HttpStatusCode.Forbidden);
            using var notFoundResponse = new HttpResponseMessage(HttpStatusCode.NotFound);
            using var conflictResponse = new HttpResponseMessage(HttpStatusCode.Conflict);
            using var serverErrorResponse = new HttpResponseMessage(HttpStatusCode.InternalServerError);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(okResponse.ToErrorOr("Code", "Desc").IsError, Is.False);
                Assert.That(badRequestResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Validation));
                Assert.That(unprocessableEntityResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Validation));
                Assert.That(unauthorizedResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
                Assert.That(forbiddenResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(notFoundResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.NotFound));
                Assert.That(conflictResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Conflict));
                Assert.That(serverErrorResponse.ToErrorOr("Code", "Desc").FirstError.Type, Is.EqualTo(ErrorType.Failure));
                Assert.That(() => HttpResponseMessageExtensions.ToErrorOr(null!, "Code", "Desc"), Throws.InstanceOf<ArgumentNullException>());
            }
        }
    }
}
