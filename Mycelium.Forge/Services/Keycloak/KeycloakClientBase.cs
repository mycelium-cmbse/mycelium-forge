// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakClientBase.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services.Keycloak
{
    using ErrorOr;

    using Mycelium.Forge.Common.Extensions;
    using Mycelium.Forge.Extensions;

    /// <summary>
    /// Base class providing shared HTTP configuration, constants, and response validation for Keycloak Admin REST API clients.
    /// </summary>
    public abstract class KeycloakClientBase
    {
        /// <summary>
        /// The error code returned when a Keycloak administration or synchronization request fails.
        /// </summary>
        public const string SyncFailedErrorCode = "Keycloak.SyncFailed";

        /// <summary>
        /// The endpoint template used when logging failures for single-user Keycloak requests.
        /// </summary>
        protected const string UserByIdEndpoint = "users/{id}";

        /// <summary>
        /// Initializes a new instance of the <see cref="KeycloakClientBase" /> class.
        /// </summary>
        /// <param name="httpClient">The injected <see cref="HttpClient" />.</param>
        /// <param name="baseUrl">The configured Keycloak base URL.</param>
        /// <param name="realm">The configured Keycloak realm name.</param>
        /// <param name="logger">The injected <see cref="ILogger" />.</param>
        protected KeycloakClientBase(HttpClient httpClient, string baseUrl, string realm, ILogger logger)
        {
            this.HttpClient = httpClient;
            this.Logger = logger;
            this.AdminRealmPath = $"admin/realms/{Uri.EscapeDataString(realm.Trim())}";
            this.HttpClient.ConfigureBaseAddress(baseUrl);
        }

        /// <summary>
        /// Gets the relative Keycloak Admin REST API path prefix for the configured realm.
        /// </summary>
        protected string AdminRealmPath { get; }

        /// <summary>
        /// Gets the <see cref="HttpClient" /> used to communicate with Keycloak.
        /// </summary>
        protected HttpClient HttpClient { get; }

        /// <summary>
        /// Gets the <see cref="ILogger" /> used for logging Keycloak request failures.
        /// </summary>
        protected ILogger Logger { get; }

        /// <summary>
        /// Executes the supplied Keycloak operation and translates unhandled exceptions into <see cref="ErrorOr{Success}" />
        /// errors while propagating caller cancellation.
        /// </summary>
        /// <param name="operation">The asynchronous Keycloak operation to execute.</param>
        /// <param name="operationDescription">A short description of the operation for error logging.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> containing the operation result or an error.</returns>
        protected Task<ErrorOr<Success>> ExecuteOperationAsync(Func<Task<ErrorOr<Success>>> operation, string operationDescription, CancellationToken cancellationToken)
        {
            return this.ExecuteOperationAsync<Success>(operation, operationDescription, cancellationToken);
        }

        /// <summary>
        /// Executes the supplied Keycloak operation and translates unhandled exceptions into <see cref="ErrorOr{TValue}" />
        /// errors while propagating caller cancellation.
        /// </summary>
        /// <typeparam name="TResult">The result value type returned by the operation.</typeparam>
        /// <param name="operation">The asynchronous Keycloak operation to execute.</param>
        /// <param name="operationDescription">A short description of the operation for error logging.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{TValue}" /> containing the operation result or an error.</returns>
        protected async Task<ErrorOr<TResult>> ExecuteOperationAsync<TResult>(Func<Task<ErrorOr<TResult>>> operation, string operationDescription, CancellationToken cancellationToken)
        {
            var sanitizedDescription = operationDescription.SanitizeForLog();

            try
            {
                return await operation.Invoke();
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                this.Logger.LogError(exception, "Failed to {Operation}", sanitizedDescription);
                return Error.Failure(SyncFailedErrorCode, exception.Message);
            }
        }

        /// <summary>
        /// Validates that the Keycloak HTTP response has a success status code, logging and translating non-success status
        /// codes into the corresponding <see cref="ErrorOr{Success}" /> error.
        /// </summary>
        /// <param name="response">The HTTP response received from Keycloak.</param>
        /// <param name="method">The HTTP method that was sent.</param>
        /// <param name="endpoint">The static endpoint template that was called.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> representing the HTTP response status.</returns>
        protected ErrorOr<Success> ValidateResponse(HttpResponseMessage response, HttpMethod method, string endpoint)
        {
            if (response.IsSuccessStatusCode)
            {
                return Result.Success;
            }

            var statusCode = (int)response.StatusCode;
            this.Logger.LogError("Keycloak request {Method} {Endpoint} failed with status code {StatusCode}", method, endpoint, statusCode);
            var description = $"Keycloak request {method} {endpoint} failed with status code {statusCode}.";

            return response.ToErrorOr(SyncFailedErrorCode, description);
        }
    }
}
