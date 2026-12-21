// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakUserSyncClient.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services.Keycloak
{
    using System.Text.Json.Nodes;

    using ErrorOr;

    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Executes runtime user profile synchronization against the Keycloak Admin REST API using an <see cref="HttpClient" />
    /// whose bearer token lifecycle is managed by <c>Duende.AccessTokenManagement</c>.
    /// </summary>
    public class KeycloakUserSyncClient : KeycloakClientBase, IKeycloakUserSyncClient
    {
        /// <summary>
        /// The logical client name registered with <c>Duende.AccessTokenManagement</c> for runtime Keycloak user
        /// synchronization.
        /// </summary>
        public const string SyncTokenClientName = "keycloak-sync";

        /// <summary>
        /// The injected <see cref="KeycloakSyncOptions" /> holding the runtime synchronization settings.
        /// </summary>
        private readonly KeycloakSyncOptions options;

        /// <summary>
        /// Initializes a new instance of the <see cref="KeycloakUserSyncClient" /> class.
        /// </summary>
        /// <param name="httpClient">The injected <see cref="HttpClient" />.</param>
        /// <param name="options">The injected <see cref="KeycloakSyncOptions" />.</param>
        /// <param name="logger">The injected <see cref="ILogger{KeycloakUserSyncClient}" />.</param>
        public KeycloakUserSyncClient(HttpClient httpClient, IOptions<KeycloakSyncOptions> options, ILogger<KeycloakUserSyncClient> logger) : base(httpClient, options.Value.BaseUrl, logger)
        {
            this.options = options.Value;
        }

        /// <summary>
        /// Asynchronously updates the profile attributes of an existing Keycloak user by fetching the current representation
        /// and merging the updated fields so existing metadata such as <c>createdTimestamp</c> is preserved.
        /// </summary>
        /// <remarks>
        /// The <c>email</c> field is owned by Keycloak via the <c>kc_action=UPDATE_EMAIL</c> OIDC flow and the
        /// <c>username</c> field is intentionally left untouched because <c>editUsernameAllowed</c> is <c>false</c> in
        /// <c>forge-realm.json</c> and scope rename (<c>ScopeAlias</c>, design section 8.5) is not yet implemented.
        /// </remarks>
        /// <param name="userId">The unique identifier of the Keycloak user.</param>
        /// <param name="firstName">The updated first name.</param>
        /// <param name="lastName">The updated last name.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the update succeeded.</returns>
        public async Task<ErrorOr<Success>> UpdateUserAsync(Guid userId, string firstName, string lastName, CancellationToken cancellationToken = default)
        {
            try
            {
                var requestUri = $"admin/realms/{this.options.Realm}/users/{userId}";
                using var getResponse = await this.HttpClient.GetAsync(requestUri, cancellationToken);
                var getStatus = this.ValidateResponse(getResponse, HttpMethod.Get, UserByIdEndpoint);

                if (getStatus.IsError)
                {
                    return getStatus.Errors;
                }

                var user = await getResponse.Content.ReadFromJsonAsync<JsonObject>(cancellationToken);

                if (user == null)
                {
                    return Error.Failure(SyncFailedErrorCode, "Keycloak returned an empty user representation.");
                }

                user["firstName"] = firstName;
                user["lastName"] = lastName;

                using var content = JsonContent.Create(user);
                using var putResponse = await this.HttpClient.PutAsync(requestUri, content, cancellationToken);

                return this.ValidateResponse(putResponse, HttpMethod.Put, UserByIdEndpoint);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                this.Logger.LogError(exception, "Failed to update Keycloak user");
                return Error.Failure(SyncFailedErrorCode, exception.Message);
            }
        }
    }
}
