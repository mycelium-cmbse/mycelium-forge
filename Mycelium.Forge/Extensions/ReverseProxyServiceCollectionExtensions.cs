// ------------------------------------------------------------------------------------------------
// <copyright file="ReverseProxyServiceCollectionExtensions.cs" company="Starion Group S.A.">
//
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
//
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using System.Net;

    using Microsoft.AspNetCore.HttpOverrides;

    /// <summary>
    /// Provides extension methods registering which reverse proxy Forge trusts for forwarded headers.
    /// </summary>
    public static class ReverseProxyServiceCollectionExtensions
    {
        /// <summary>
        /// The configuration key holding the IP address of the trusted reverse proxy.
        /// </summary>
        private const string KnownProxyKey = "ReverseProxy:KnownProxy";

        /// <summary>
        /// The configuration key holding the CIDR network the trusted reverse proxy connects from.
        /// </summary>
        private const string KnownNetworkKey = "ReverseProxy:KnownNetwork";

        /// <param name="services">The <see cref="IServiceCollection" /> to configure.</param>
        extension(IServiceCollection services)
        {
            /// <summary>
            /// Trusts <c>X-Forwarded-For</c> and <c>X-Forwarded-Proto</c> only from the configured reverse proxy address or network,
            /// and validates both at startup.
            /// </summary>
            /// <param name="configuration">The application configuration.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddReverseProxyOptions(IConfiguration configuration)
            {
                ArgumentNullException.ThrowIfNull(services);
                ArgumentNullException.ThrowIfNull(configuration);

                var knownProxyValue = configuration[KnownProxyKey];
                var isKnownProxyValid = IPAddress.TryParse(knownProxyValue, out var knownProxy);
                var knownNetworkValue = configuration[KnownNetworkKey];
                var isKnownNetworkValid = System.Net.IPNetwork.TryParse(knownNetworkValue, out var knownNetwork);

                services.AddOptions<ForwardedHeadersOptions>()
                    .Configure(options =>
                    {
                        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                        options.RequireHeaderSymmetry = true;

                        if (isKnownProxyValid)
                        {
                            options.KnownProxies.Add(knownProxy);
                        }

                        if (isKnownNetworkValid)
                        {
                            options.KnownIPNetworks.Add(knownNetwork);
                        }
                    })
                    .Validate(_ => string.IsNullOrWhiteSpace(knownProxyValue) || isKnownProxyValid, $"{KnownProxyKey} must be a valid IP address.")
                    .Validate(_ => string.IsNullOrWhiteSpace(knownNetworkValue) || isKnownNetworkValid, $"{KnownNetworkKey} must be a valid CIDR network.")
                    .ValidateOnStart();

                return services;
            }
        }
    }
}
