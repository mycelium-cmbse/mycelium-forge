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
            /// Registers <see cref="KeycloakSyncOptions" />, <c>Duende.AccessTokenManagement</c> client-credentials token
            /// management for the runtime <c>forge-sync</c> client, and the typed <see cref="IKeycloakUserSyncClient" /> HTTP
            /// client.
            /// </summary>
            /// <param name="configuration">The application configuration root.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddKeycloakUserSync(IConfiguration configuration)
            {
                services.AddOptionsSection<KeycloakSyncOptions>(configuration);
                services.AddHttpClient(ClientCredentialsTokenManagementDefaults.BackChannelHttpClientName, client => client.Timeout = TimeSpan.FromSeconds(10));
                services.AddClientCredentialsTokenManagement();

                services.AddOptions<ClientCredentialsClient>(KeycloakClientDefaults.SyncTokenClientName)
                    .Configure<IOptionsMonitor<KeycloakSyncOptions>>(ConfigureSyncTokenClient);

                services.AddHttpClient<IKeycloakUserSyncClient, KeycloakUserSyncClient>(client => client.Timeout = TimeSpan.FromSeconds(10))
                    .AddClientCredentialsTokenHandler(ClientCredentialsClientName.Parse(KeycloakClientDefaults.SyncTokenClientName));

                return services;
            }

            /// <summary>
            /// Registers <see cref="KeycloakSeedOptions" /> and the typed <see cref="IKeycloakSeedClient" /> HTTP client used by
            /// the one-shot bootstrap and development seeding commands.
            /// </summary>
            /// <param name="configuration">The application configuration root.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddKeycloakSeeder(IConfiguration configuration)
            {
                services.AddOptionsSection<KeycloakSeedOptions>(configuration);
                services.AddHttpClient<IKeycloakSeedClient, KeycloakSeedClient>(client => client.Timeout = TimeSpan.FromSeconds(10));

                return services;
            }
        }

        /// <summary>
        /// Configures the named <see cref="ClientCredentialsClient" /> used by <c>Duende.AccessTokenManagement</c> from the
        /// resolved <see cref="KeycloakSyncOptions" /> without throwing when Keycloak is unconfigured.
        /// </summary>
        /// <param name="client">The <see cref="ClientCredentialsClient" /> options instance to populate.</param>
        /// <param name="optionsMonitor">
        /// The <see cref="IOptionsMonitor{KeycloakSyncOptions}" /> providing synchronization
        /// settings.
        /// </param>
        private static void ConfigureSyncTokenClient(ClientCredentialsClient client, IOptionsMonitor<KeycloakSyncOptions> optionsMonitor)
        {
            var syncOptions = optionsMonitor.CurrentValue;

            if (!string.IsNullOrWhiteSpace(syncOptions.BaseUrl) &&
                !string.IsNullOrWhiteSpace(syncOptions.Realm) &&
                Uri.TryCreate($"{syncOptions.BaseUrl.TrimEnd('/')}/realms/{syncOptions.Realm}/protocol/openid-connect/token", UriKind.Absolute, out var tokenEndpoint))
            {
                client.TokenEndpoint = tokenEndpoint;
            }

            if (ClientId.TryParse(syncOptions.ClientId, out var clientId, out _))
            {
                client.ClientId = clientId;
            }

            if (ClientSecret.TryParse(syncOptions.ClientSecret, out var clientSecret, out _))
            {
                client.ClientSecret = clientSecret;
            }
        }
    }
}
