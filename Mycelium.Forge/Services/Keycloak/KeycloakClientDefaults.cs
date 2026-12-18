// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakClientDefaults.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services.Keycloak
{
    using System.Net;

    using ErrorOr;

    /// <summary>
    /// Shared constants and HTTP response helpers for clients communicating with the Keycloak Admin REST API.
    /// </summary>
    public static class KeycloakClientDefaults
    {
        /// <summary>
        /// The error code returned when a Keycloak administration or synchronization request fails.
        /// </summary>
        public const string SyncFailedErrorCode = "Keycloak.SyncFailed";

        /// <summary>
        /// The logical client name registered with <c>Duende.AccessTokenManagement</c> for runtime Keycloak user
        /// synchronization.
        /// </summary>
        public const string SyncTokenClientName = "keycloak-sync";

        /// <summary>
        /// The endpoint template used when logging failures for single-user Keycloak requests.
        /// </summary>
        public const string UserByIdEndpoint = "users/{id}";

        /// <summary>
        /// Configures <see cref="HttpClient.BaseAddress" /> with a trailing slash when <paramref name="baseUrl" /> is
        /// non-whitespace so relative request paths preserve any Keycloak <c>http-relative-path</c> prefix (such as
        /// <c>/auth/</c>).
        /// </summary>
        /// <param name="httpClient">The <see cref="HttpClient" /> instance to configure.</param>
        /// <param name="baseUrl">The configured Keycloak base URL.</param>
        public static void ConfigureBaseAddress(HttpClient httpClient, string baseUrl)
        {
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                httpClient.BaseAddress = new Uri($"{baseUrl.TrimEnd('/')}/");
            }
        }

        /// <summary>
        /// Validates that the Keycloak HTTP response has a success status code, logging and translating non-success status
        /// codes into the corresponding <see cref="ErrorOr{Success}" /> error.
        /// </summary>
        /// <param name="response">The HTTP response received from Keycloak.</param>
        /// <param name="method">The HTTP method that was sent.</param>
        /// <param name="endpoint">The static endpoint template that was called.</param>
        /// <param name="logger">The <see cref="ILogger" /> used to record failed requests.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> representing the HTTP response status.</returns>
        public static ErrorOr<Success> EnsureSuccessStatus(HttpResponseMessage response, HttpMethod method, string endpoint, ILogger logger)
        {
            if (response.IsSuccessStatusCode)
            {
                return Result.Success;
            }

            var statusCode = (int)response.StatusCode;
            logger.LogError("Keycloak admin request {Method} {Endpoint} failed with status code {StatusCode}", method, endpoint, statusCode);
            var description = $"Keycloak request {method} {endpoint} failed with status code {statusCode}.";

            return response.StatusCode switch
            {
                HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => Error.Validation(SyncFailedErrorCode, description),
                HttpStatusCode.Unauthorized => Error.Unauthorized(SyncFailedErrorCode, description),
                HttpStatusCode.Forbidden => Error.Forbidden(SyncFailedErrorCode, description),
                HttpStatusCode.NotFound => Error.NotFound(SyncFailedErrorCode, description),
                HttpStatusCode.Conflict => Error.Conflict(SyncFailedErrorCode, description),
                _ => Error.Failure(SyncFailedErrorCode, description)
            };
        }
    }
}
