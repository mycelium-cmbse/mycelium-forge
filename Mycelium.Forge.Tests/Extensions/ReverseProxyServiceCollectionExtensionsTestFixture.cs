// ------------------------------------------------------------------------------------------------
// <copyright file="ReverseProxyServiceCollectionExtensionsTestFixture.cs" company="Starion Group S.A.">
//
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using System.Collections.Generic;
    using System.Net;
    using System.Threading.Tasks;

    using Microsoft.AspNetCore.Builder;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.HttpOverrides;
    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging.Abstractions;
    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class ReverseProxyServiceCollectionExtensionsTestFixture
    {
        [TestCase("10.129.4.7", "https")]
        [TestCase("10.132.0.1", "http")]
        public async Task VerifyForwardedHeadersAreOnlyAcceptedFromTheKnownNetwork(string remoteAddress, string expectedScheme)
        {
            using var provider = CreateProvider(null, "10.128.0.0/14");
            var context = CreateForwardedContext(remoteAddress, true);

            await CreateMiddleware(provider).Invoke(context);

            Assert.That(context.Request.Scheme, Is.EqualTo(expectedScheme));
        }

        [TestCase("192.0.2.10", "https")]
        [TestCase("192.0.2.11", "http")]
        public async Task VerifyForwardedHeadersAreOnlyAcceptedFromTheKnownProxy(string remoteAddress, string expectedScheme)
        {
            using var provider = CreateProvider("192.0.2.10", null);
            var context = CreateForwardedContext(remoteAddress, true);

            await CreateMiddleware(provider).Invoke(context);

            Assert.That(context.Request.Scheme, Is.EqualTo(expectedScheme));
        }

        [Test]
        public async Task VerifyAsymmetricForwardedHeadersAreRejected()
        {
            using var provider = CreateProvider(null, "10.128.0.0/14");
            var context = CreateForwardedContext("10.129.4.7", false);

            await CreateMiddleware(provider).Invoke(context);

            Assert.That(context.Request.Scheme, Is.EqualTo("http"));
        }

        [TestCase("ReverseProxy:KnownProxy", "192.0.2.10/24")]
        [TestCase("ReverseProxy:KnownProxy", "invalid-proxy")]
        [TestCase("ReverseProxy:KnownNetwork", "10.128.0.0")]
        [TestCase("ReverseProxy:KnownNetwork", "10.128.0.0/33")]
        public void VerifyInvalidReverseProxySettingsFailAtStartup(string key, string value)
        {
            using var provider = key == "ReverseProxy:KnownProxy" ? CreateProvider(value, null) : CreateProvider(null, value);

            var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IStartupValidator>().Validate());

            Assert.That(exception.Message, Does.Contain(key));
        }

        private static ServiceProvider CreateProvider(string? knownProxy, string? knownNetwork)
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ReverseProxy:KnownProxy"] = knownProxy,
                    ["ReverseProxy:KnownNetwork"] = knownNetwork
                })
                .Build();

            return new ServiceCollection().AddReverseProxyOptions(configuration).BuildServiceProvider();
        }

        private static ForwardedHeadersMiddleware CreateMiddleware(ServiceProvider provider)
        {
            return new ForwardedHeadersMiddleware(_ => Task.CompletedTask, NullLoggerFactory.Instance, provider.GetRequiredService<IOptions<ForwardedHeadersOptions>>());
        }

        private static DefaultHttpContext CreateForwardedContext(string remoteAddress, bool includeForwardedFor)
        {
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = IPAddress.Parse(remoteAddress);
            context.Request.Scheme = "http";
            context.Request.Headers[ForwardedHeadersDefaults.XForwardedProtoHeaderName] = "https";

            if (includeForwardedFor)
            {
                context.Request.Headers[ForwardedHeadersDefaults.XForwardedForHeaderName] = "198.51.100.20";
            }

            return context;
        }
    }
}
