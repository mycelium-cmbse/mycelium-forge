// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakServiceCollectionExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using Duende.AccessTokenManagement;

    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Helpers;
    using Mycelium.Forge.Services.Keycloak;

    /// <summary>
    /// Extension methods for registering runtime Keycloak user synchronization and one-shot Keycloak seeding clients in
    /// <see cref="IServiceCollection" />.
    /// </summary>
    public static class KeycloakServiceCollectionExtensions
    {
        /// <param name="services">The <see cref="IServiceCollection" /> to configure.</param>
        extension(IServiceCollection services)
        {
            /// <summary>
            /// Registers and validates <see cref="KeycloakSyncOptions" />, <c>Duende.AccessTokenManagement</c> client-credentials
            /// token management for the runtime <c>forge-sync</c> client, and the typed <see cref="IKeycloakUserSyncClient" />
            /// HTTP client.
            /// </summary>
            /// <param name="configuration">The application configuration root.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddKeycloakUserSync(IConfiguration configuration)
            {
                ArgumentNullException.ThrowIfNull(services);
                ArgumentNullException.ThrowIfNull(configuration);

                services.AddOptions<KeycloakSyncOptions>()
                    .Bind(configuration.GetSection(KeycloakSyncOptions.SectionName))
                    .Validate(options => UrlValidator.IsValidHttpUrl(options.BaseUrl), "Keycloak:BaseUrl must be a valid absolute HTTP or HTTPS URL.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.Realm), "Keycloak:Realm is required.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.ClientId) && ClientId.TryParse(options.ClientId.Trim(), out _, out _), "Keycloak:ClientId is required and must be a valid client identifier.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.ClientSecret) && ClientSecret.TryParse(options.ClientSecret.Trim(), out _, out _), "Keycloak:ClientSecret is required and must be a valid client secret.")
                    .ValidateOnStart();

                services.AddHttpClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
                services.AddClientCredentialsTokenManagement();

                services.AddOptions<ClientCredentialsClient>(KeycloakUserSyncClient.SyncTokenClientName)
                    .Configure<IOptions<KeycloakSyncOptions>>(ConfigureSyncTokenClient);

                services.AddHttpClient<IKeycloakUserSyncClient, KeycloakUserSyncClient>(client => client.Timeout = TimeSpan.FromSeconds(10))
                    .AddDefaultAccessTokenResiliency()
                    .AddClientCredentialsTokenHandler(ClientCredentialsClientName.Parse(KeycloakUserSyncClient.SyncTokenClientName));

                return services;
            }

            /// <summary>
            /// Registers and validates <see cref="KeycloakSeedOptions" /> and the typed <see cref="IKeycloakSeedClient" /> HTTP
            /// client used by the one-shot bootstrap and development seeding commands.
            /// </summary>
            /// <param name="configuration">The application configuration root.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddKeycloakSeeder(IConfiguration configuration)
            {
                ArgumentNullException.ThrowIfNull(services);
                ArgumentNullException.ThrowIfNull(configuration);

                services.AddOptions<KeycloakSeedOptions>()
                    .Bind(configuration.GetSection(KeycloakSeedOptions.SectionName))
                    .Validate(options => UrlValidator.IsValidHttpUrl(options.BaseUrl), "Keycloak:BaseUrl must be a valid absolute HTTP or HTTPS URL.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.Realm), "Keycloak:Realm is required.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.AdminUsername), "Keycloak:AdminUsername is required.")
                    .Validate(options => !string.IsNullOrWhiteSpace(options.AdminPassword), "Keycloak:AdminPassword is required.")
                    .ValidateOnStart();

                services.AddHttpClient<IKeycloakSeedClient, KeycloakSeedClient>(client => client.Timeout = TimeSpan.FromSeconds(10));

                return services;
            }
        }

        /// <summary>
        /// Configures the named <see cref="ClientCredentialsClient" /> used by <c>Duende.AccessTokenManagement</c> from the
        /// validated <see cref="KeycloakSyncOptions" />.
        /// </summary>
        /// <param name="client">The <see cref="ClientCredentialsClient" /> options instance to populate.</param>
        /// <param name="options">
        /// The <see cref="IOptions{KeycloakSyncOptions}" /> providing synchronization settings.
        /// </param>
        private static void ConfigureSyncTokenClient(ClientCredentialsClient client, IOptions<KeycloakSyncOptions> options)
        {
            var syncOptions = options.Value;

            client.HttpClientName = KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName;
            client.TokenEndpoint = new Uri($"{syncOptions.BaseUrl.Trim().TrimEnd('/')}/realms/{Uri.EscapeDataString(syncOptions.Realm.Trim())}/protocol/openid-connect/token");
            client.ClientId = ClientId.Parse(syncOptions.ClientId.Trim());
            client.ClientSecret = ClientSecret.Parse(syncOptions.ClientSecret.Trim());
        }
    }
}
