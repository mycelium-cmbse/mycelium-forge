// ------------------------------------------------------------------------------------------------
// <copyright file="ForwardedHeadersTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests
{
    using System;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;

    using Microsoft.AspNetCore.Hosting;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Mvc.Testing;
    using Microsoft.AspNetCore.TestHost;
    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Services;

    /// <summary>
    /// Verifies that a request forwarded from a TLS-terminating reverse proxy is honoured instead of
    /// being redirect-looped back to itself.
    /// </summary>
    [TestFixture]
    public class ForwardedHeadersTestFixture
    {
        private WebApplicationFactory<Program> factory;

        [SetUp]
        public void SetUp()
        {
            var forgeContextMock = new Mock<IForgeContext>();
            forgeContextMock.Setup(x => x.ForgeId).Returns(Guid.NewGuid());

            // UseHttpsRedirection/UseHsts only run outside Development (Program.cs), so the
            // redirect behaviour this fixture is guarding against only exists in Production.
            // https_port is set explicitly because the in-memory test server has no HTTPS endpoint
            // for UseHttpsRedirection to infer one from - without it, it can't redirect at all.
            this.factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.UseEnvironment("Production");
                    builder.UseSetting("https_port", "443");
                    builder.UseSetting("Authentication:ClientId", "forge-web");
                    builder.UseSetting("Authentication:Authority", "https://localhost");
                    builder.UseSetting("Keycloak:BaseUrl", "http://localhost:8081");
                    builder.UseSetting("Keycloak:ClientSecret", "test-secret");
                    builder.UseSetting("ReverseProxy:KnownNetwork", "10.128.0.0/14");

                    builder.ConfigureTestServices(services => { services.AddSingleton(forgeContextMock.Object); });
                });
        }

        [TearDown]
        public void TearDown()
        {
            this.factory.Dispose();
        }

        [TestCase("10.129.4.7", HttpStatusCode.OK)]
        [TestCase("192.0.2.10", HttpStatusCode.TemporaryRedirect)]
        public async Task Verify_that_X_Forwarded_Proto_https_is_honoured_only_from_the_known_network(string remoteAddress, HttpStatusCode expectedStatusCode)
        {
            var context = await this.factory.Server.SendAsync(httpContext =>
            {
                httpContext.Request.Method = HttpMethods.Get;
                httpContext.Request.Path = "/healthz";
                httpContext.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
                httpContext.Request.Headers["X-Forwarded-For"] = "198.51.100.20";
                httpContext.Request.Headers["X-Forwarded-Proto"] = "https";
            });

            Assert.That(context.Response.StatusCode, Is.EqualTo((int)expectedStatusCode));
        }

        [Test]
        public async Task Verify_that_a_request_without_X_Forwarded_Proto_is_still_redirected_to_https()
        {
            var client = this.factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

            var response = await client.GetAsync("/healthz");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.TemporaryRedirect));
                Assert.That(response.Headers.Location?.Scheme, Is.EqualTo("https"));
            }
        }
    }
}
