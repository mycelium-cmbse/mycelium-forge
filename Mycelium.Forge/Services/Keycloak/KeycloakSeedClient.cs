// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSeedClient.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services.Keycloak
{
    using System.Collections.Concurrent;
    using System.Net;
    using System.Net.Http.Headers;
    using System.Text.Json;

    using ErrorOr;

    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Extensions;

    /// <summary>
    /// Executes user seeding and realm role administration operations against the Keycloak Admin REST API using the master
    /// realm administrator credentials.
    /// </summary>
    /// <remarks>
    /// Tokens are requested per operation without caching: this client only runs during one-shot seeding where the extra
    /// token requests have negligible cost, keeping the client stateless.
    /// </remarks>
    public class KeycloakSeedClient : KeycloakClientBase, IKeycloakSeedClient
    {
        /// <summary>
        /// The maximum number of users fetched per page when deleting existing realm users.
        /// </summary>
        public const int UsersPageSize = 100;

        /// <summary>
        /// The maximum number of concurrent user deletion requests issued per page batch.
        /// </summary>
        public const int MaxDeleteConcurrency = 8;

        /// <summary>
        /// The injected <see cref="KeycloakSeedOptions" /> holding the Keycloak seeding settings.
        /// </summary>
        private readonly KeycloakSeedOptions options;

        /// <summary>
        /// Initializes a new instance of the <see cref="KeycloakSeedClient" /> class.
        /// </summary>
        /// <param name="httpClient">The injected <see cref="HttpClient" />.</param>
        /// <param name="options">The injected <see cref="KeycloakSeedOptions" />.</param>
        /// <param name="logger">The injected <see cref="ILogger{KeycloakSeedClient}" />.</param>
        public KeycloakSeedClient(HttpClient httpClient, IOptions<KeycloakSeedOptions> options, ILogger<KeycloakSeedClient> logger) : base(httpClient, options.Value.BaseUrl, options.Value.Realm, logger)
        {
            this.options = options.Value;
        }

        /// <summary>
        /// Asynchronously checks whether a Keycloak user with the specified identifier exists in the configured realm.
        /// </summary>
        /// <param name="userId">The unique identifier of the Keycloak user.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{TValue}" /> containing <see langword="true" /> if the user exists,
        /// <see langword="false" /> if not found, or an error if the request failed.
        /// </returns>
        public Task<ErrorOr<bool>> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default)
        {
            return this.ExecuteAdminOperationAsync<bool>(async accessToken =>
            {
                var requestUri = $"{this.AdminRealmPath}/users/{userId}";
                using var response = await this.SendAuthenticatedAsync(HttpMethod.Get, requestUri, accessToken, null, cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    return false;
                }

                var statusResult = this.ValidateResponse(response, HttpMethod.Get, UserByIdEndpoint);
                return statusResult.Errors;
            }, "check Keycloak user existence", cancellationToken);
        }

        /// <summary>
        /// Asynchronously deletes all non-service-account users in the configured Keycloak realm across paginated batches.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the deletion succeeded.</returns>
        public Task<ErrorOr<Success>> DeleteAllUsersAsync(CancellationToken cancellationToken = default)
        {
            const string operationDescription = "delete existing Keycloak users";
            var sanitizedDescription = operationDescription.SanitizeForLog();

            return this.ExecuteOperationAsync(async () =>
            {
                var offset = 0;
                var hasMoreUsers = true;

                while (hasMoreUsers)
                {
                    var tokenResult = await this.GetAdminTokenAsync(cancellationToken);

                    if (tokenResult.IsError)
                    {
                        this.Logger.LogError("Failed to {Operation}: {Errors}", sanitizedDescription, tokenResult.Errors.ToJoinedDescriptions());
                        return tokenResult.Errors;
                    }

                    var accessToken = tokenResult.Value;
                    var usersPageResult = await this.GetUsersPageAsync(offset, accessToken, cancellationToken);

                    if (usersPageResult.IsError)
                    {
                        return usersPageResult.Errors;
                    }

                    var existingUsers = usersPageResult.Value;
                    var deletableIds = GetDeletableUserIds(existingUsers);
                    var deleteResult = await this.DeleteUsersBatchAsync(deletableIds, accessToken, cancellationToken);

                    if (deleteResult.IsError)
                    {
                        return deleteResult.Errors;
                    }

                    offset += existingUsers.Count - deletableIds.Count;
                    hasMoreUsers = existingUsers.Count >= UsersPageSize;
                }

                return Result.Success;
            }, operationDescription, cancellationToken);
        }

        /// <summary>
        /// Asynchronously imports a collection of user representations into the configured Keycloak realm using partial import.
        /// </summary>
        /// <param name="users">The user representation payloads to import.</param>
        /// <param name="overwriteExisting">
        /// <see langword="true" /> to overwrite existing users (<c>OVERWRITE</c>); <see langword="false" /> to skip them
        /// (<c>SKIP</c>).
        /// </param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the import succeeded.</returns>
        public Task<ErrorOr<Success>> PartialImportUsersAsync(IEnumerable<object> users, bool overwriteExisting, CancellationToken cancellationToken = default)
        {
            return this.ExecuteAdminOperationAsync(async accessToken =>
            {
                var payload = new
                {
                    ifResourceExists = overwriteExisting ? "OVERWRITE" : "SKIP",
                    users
                };

                using var content = JsonContent.Create(payload);
                var requestUri = $"{this.AdminRealmPath}/partialImport";
                using var response = await this.SendAuthenticatedAsync(HttpMethod.Post, requestUri, accessToken, content, cancellationToken);

                return this.ValidateResponse(response, HttpMethod.Post, "partialImport");
            }, "import Keycloak users", cancellationToken);
        }

        /// <summary>
        /// Asynchronously assigns the specified realm roles to a Keycloak user.
        /// </summary>
        /// <param name="userId">The unique identifier of the Keycloak user.</param>
        /// <param name="roleNames">The names of the realm roles to assign.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the role assignment succeeded.</returns>
        public Task<ErrorOr<Success>> AssignRealmRolesAsync(Guid userId, IEnumerable<string> roleNames, CancellationToken cancellationToken = default)
        {
            var roleNameList = roleNames.ToList();

            if (roleNameList.Count == 0)
            {
                return ErrorOrFactory.FromAsync(Result.Success);
            }

            return this.ExecuteAdminOperationAsync(async accessToken =>
            {
                var roleResults = await Task.WhenAll(roleNameList.Select(roleName => this.GetRealmRoleAsync(roleName, accessToken, cancellationToken)));
                var failedRole = Array.Find(roleResults, result => result.IsError);

                if (failedRole.IsError)
                {
                    return failedRole.Errors;
                }

                var roles = roleResults.Select(result => result.Value).ToArray();
                using var content = JsonContent.Create(roles);
                var requestUri = $"{this.AdminRealmPath}/users/{userId}/role-mappings/realm";
                using var response = await this.SendAuthenticatedAsync(HttpMethod.Post, requestUri, accessToken, content, cancellationToken);

                return this.ValidateResponse(response, HttpMethod.Post, "users/{id}/role-mappings/realm");
            }, "assign Keycloak roles", cancellationToken);
        }

        /// <summary>
        /// Filters the supplied Keycloak user JSON representations and returns the identifiers of deletable users.
        /// </summary>
        /// <param name="users">The JSON user representations returned by Keycloak.</param>
        /// <returns>A list of user identifiers eligible for deletion.</returns>
        private static List<string> GetDeletableUserIds(List<JsonElement> users)
        {
            List<string> deletableIds = [];

            foreach (var user in users)
            {
                if (IsDeletableUser(user, out var deletableUserId))
                {
                    deletableIds.Add(deletableUserId);
                }
            }

            return deletableIds;
        }

        /// <summary>
        /// Determines whether the supplied Keycloak user JSON representation represents a non-service-account user with a
        /// valid identifier that can be deleted during development seeding.
        /// </summary>
        /// <param name="user">The JSON user representation returned by Keycloak.</param>
        /// <param name="userId">When this method returns <see langword="true" />, contains the user identifier.</param>
        /// <returns><see langword="true" /> if the user should be deleted; otherwise <see langword="false" />.</returns>
        private static bool IsDeletableUser(JsonElement user, out string userId)
        {
            userId = string.Empty;

            if (user.TryGetProperty("serviceAccountClientId", out var serviceAccountProperty) &&
                serviceAccountProperty.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(serviceAccountProperty.GetString()))
            {
                return false;
            }

            if (!user.TryGetProperty("id", out var idProperty) ||
                idProperty.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            var candidateId = idProperty.GetString();

            if (string.IsNullOrWhiteSpace(candidateId))
            {
                return false;
            }

            userId = candidateId;
            return true;
        }

        /// <summary>
        /// Acquires an administrator access token, runs the supplied Keycloak operation, and translates failures into
        /// <see cref="ErrorOr{Success}" /> errors.
        /// </summary>
        /// <param name="operation">The operation to execute with the acquired bearer token.</param>
        /// <param name="operationDescription">A short description of the operation for error logging.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> containing the operation result or an error.</returns>
        private Task<ErrorOr<Success>> ExecuteAdminOperationAsync(Func<string, Task<ErrorOr<Success>>> operation, string operationDescription, CancellationToken cancellationToken)
        {
            return this.ExecuteAdminOperationAsync<Success>(operation, operationDescription, cancellationToken);
        }

        /// <summary>
        /// Acquires an administrator access token, runs the supplied Keycloak operation, and translates failures into
        /// <see cref="ErrorOr{TValue}" /> errors.
        /// </summary>
        /// <typeparam name="TResult">The result value type returned by the operation.</typeparam>
        /// <param name="operation">The operation to execute with the acquired bearer token.</param>
        /// <param name="operationDescription">A short description of the operation for error logging.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{TValue}" /> containing the operation result or an error.</returns>
        private Task<ErrorOr<TResult>> ExecuteAdminOperationAsync<TResult>(Func<string, Task<ErrorOr<TResult>>> operation, string operationDescription, CancellationToken cancellationToken)
        {
            var sanitizedDescription = operationDescription.SanitizeForLog();

            return this.ExecuteOperationAsync(async () =>
            {
                var tokenResult = await this.GetAdminTokenAsync(cancellationToken);

                if (tokenResult.IsError)
                {
                    this.Logger.LogError("Failed to {Operation}: {Errors}", sanitizedDescription, tokenResult.Errors.ToJoinedDescriptions());
                    return tokenResult.Errors;
                }

                return await operation.Invoke(tokenResult.Value);
            }, operationDescription, cancellationToken);
        }

        /// <summary>
        /// Fetches a single paginated batch of users from the configured Keycloak realm.
        /// </summary>
        /// <param name="offset">The zero-based index of the first user to retrieve.</param>
        /// <param name="accessToken">The Keycloak administrator access token.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{TValue}" /> containing the retrieved user representations or an error.</returns>
        private async Task<ErrorOr<List<JsonElement>>> GetUsersPageAsync(int offset, string accessToken, CancellationToken cancellationToken)
        {
            var requestUri = $"{this.AdminRealmPath}/users?first={offset}&max={UsersPageSize}";
            using var response = await this.SendAuthenticatedAsync(HttpMethod.Get, requestUri, accessToken, null, cancellationToken);
            var statusResult = this.ValidateResponse(response, HttpMethod.Get, "users");

            if (statusResult.IsError)
            {
                return statusResult.Errors;
            }

            var existingUsers = await response.Content.ReadFromJsonAsync<List<JsonElement>>(cancellationToken);
            return existingUsers ?? [];
        }

        /// <summary>
        /// Deletes the specified batch of users with bounded concurrency using the supplied administrator access token.
        /// </summary>
        /// <param name="userIds">The identifiers of the users to delete.</param>
        /// <param name="accessToken">The Keycloak administrator access token.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether all deletions succeeded.</returns>
        private async Task<ErrorOr<Success>> DeleteUsersBatchAsync(List<string> userIds, string accessToken, CancellationToken cancellationToken)
        {
            if (userIds.Count == 0)
            {
                return Result.Success;
            }

            var failures = new ConcurrentQueue<List<Error>>();

            var parallelOptions = new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxDeleteConcurrency,
                CancellationToken = cancellationToken
            };

            await Parallel.ForEachAsync(userIds, parallelOptions, async (userId, token) =>
            {
                var deleteResult = await this.DeleteUserAsync(userId, accessToken, token);

                if (deleteResult.IsError)
                {
                    failures.Enqueue(deleteResult.Errors);
                }
            });

            if (failures.TryDequeue(out var firstErrors))
            {
                return firstErrors;
            }

            return Result.Success;
        }

        /// <summary>
        /// Deletes an individual user by identifier using the supplied administrator access token.
        /// </summary>
        /// <param name="userId">The unique identifier of the user to delete.</param>
        /// <param name="accessToken">The Keycloak administrator access token.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the deletion succeeded.</returns>
        private async Task<ErrorOr<Success>> DeleteUserAsync(string userId, string accessToken, CancellationToken cancellationToken)
        {
            var requestUri = $"{this.AdminRealmPath}/users/{Uri.EscapeDataString(userId)}";
            using var response = await this.SendAuthenticatedAsync(HttpMethod.Delete, requestUri, accessToken, null, cancellationToken);

            return this.ValidateResponse(response, HttpMethod.Delete, UserByIdEndpoint);
        }

        /// <summary>
        /// Retrieves a realm role JSON representation from Keycloak.
        /// </summary>
        /// <param name="roleName">The name of the realm role.</param>
        /// <param name="accessToken">The Keycloak administrator access token.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{JsonElement}" /> containing the role representation or an error.</returns>
        private async Task<ErrorOr<JsonElement>> GetRealmRoleAsync(string roleName, string accessToken, CancellationToken cancellationToken)
        {
            var requestUri = $"{this.AdminRealmPath}/roles/{Uri.EscapeDataString(roleName)}";
            using var response = await this.SendAuthenticatedAsync(HttpMethod.Get, requestUri, accessToken, null, cancellationToken);
            var statusResult = this.ValidateResponse(response, HttpMethod.Get, "roles/{roleName}");

            if (statusResult.IsError)
            {
                return statusResult.Errors;
            }

            return await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
        }

        /// <summary>
        /// Requests a master realm administrator access token from Keycloak using the configured admin credentials.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{TValue}" /> containing the access token or an error.</returns>
        private async Task<ErrorOr<string>> GetAdminTokenAsync(CancellationToken cancellationToken)
        {
            var parameters = new Dictionary<string, string>
            {
                { "grant_type", "password" },
                { "client_id", "admin-cli" },
                { "username", this.options.AdminUsername },
                { "password", this.options.AdminPassword }
            };

            using var form = new FormUrlEncodedContent(parameters);
            using var response = await this.HttpClient.PostAsync("realms/master/protocol/openid-connect/token", form, cancellationToken);
            var statusResult = this.ValidateResponse(response, HttpMethod.Post, "protocol/openid-connect/token");

            if (statusResult.IsError)
            {
                return response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
                    ? Error.Unauthorized(SyncFailedErrorCode, statusResult.FirstError.Description)
                    : statusResult.Errors;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);

            var token = document.RootElement.TryGetProperty("access_token", out var accessTokenProperty) && accessTokenProperty.ValueKind == JsonValueKind.String
                ? accessTokenProperty.GetString()
                : null;

            if (string.IsNullOrWhiteSpace(token))
            {
                return Error.Failure(SyncFailedErrorCode, "Keycloak admin token response did not contain an access token.");
            }

            return token;
        }

        /// <summary>
        /// Sends an HTTP request with a per-request bearer authorization header.
        /// </summary>
        /// <param name="method">The HTTP method to send.</param>
        /// <param name="requestUri">The relative request URI.</param>
        /// <param name="accessToken">The bearer access token.</param>
        /// <param name="content">The optional HTTP request content.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The <see cref="HttpResponseMessage" /> returned by Keycloak.</returns>
        private async Task<HttpResponseMessage> SendAuthenticatedAsync(HttpMethod method, string requestUri, string accessToken, HttpContent content, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(method, requestUri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = content;

            return await this.HttpClient.SendAsync(request, cancellationToken);
        }
    }
}
