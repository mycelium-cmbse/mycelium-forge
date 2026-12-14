// ------------------------------------------------------------------------------------------------
// <copyright file="ErrorExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Api
{
    using System.IO;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.AspNetCore.Http;
    using Microsoft.Extensions.DependencyInjection;

    using Mycelium.Forge.Api;

    [TestFixture]
    public class ErrorExtensionsTestFixture
    {
        [Test]
        public async Task VerifyToHttpResult()
        {
            await using var services = new ServiceCollection().AddLogging().BuildServiceProvider();

            var unauthorizedStatus = await ExecuteResultAsync(Error.Unauthorized().ToHttpResult(), services);
            var forbiddenStatus = await ExecuteResultAsync(Error.Forbidden().ToHttpResult(), services);
            var notFoundStatus = await ExecuteResultAsync(Error.NotFound().ToHttpResult(), services);
            var (conflictStatus, conflictBody) = await ExecuteResultWithBodyAsync(Error.Conflict(description: "Already exists").ToHttpResult(), services);
            var (validationStatus, validationBody) = await ExecuteResultWithBodyAsync(Error.Validation(description: "Invalid input").ToHttpResult(), services);
            var failureStatus = await ExecuteResultAsync(Error.Failure().ToHttpResult(), services);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthorizedStatus, Is.EqualTo(StatusCodes.Status401Unauthorized));
                Assert.That(forbiddenStatus, Is.EqualTo(StatusCodes.Status403Forbidden));
                Assert.That(notFoundStatus, Is.EqualTo(StatusCodes.Status404NotFound));
                Assert.That(conflictStatus, Is.EqualTo(StatusCodes.Status409Conflict));
                Assert.That(conflictBody, Does.Contain("Already exists"));
                Assert.That(validationStatus, Is.EqualTo(StatusCodes.Status400BadRequest));
                Assert.That(validationBody, Does.Contain("Invalid input"));
                Assert.That(failureStatus, Is.EqualTo(StatusCodes.Status500InternalServerError));
            }
        }

        private static async Task<int> ExecuteResultAsync(IResult result, ServiceProvider services)
        {
            var (statusCode, _) = await ExecuteResultWithBodyAsync(result, services);
            return statusCode;
        }

        private static async Task<(int StatusCode, string Body)> ExecuteResultWithBodyAsync(IResult result, ServiceProvider services)
        {
            var httpContext = new DefaultHttpContext
            {
                RequestServices = services
            };

            await using var bodyStream = new MemoryStream();
            httpContext.Response.Body = bodyStream;

            await result.ExecuteAsync(httpContext);

            bodyStream.Position = 0;
            using var reader = new StreamReader(bodyStream);
            var body = await reader.ReadToEndAsync();
            return (httpContext.Response.StatusCode, body);
        }
    }
}
