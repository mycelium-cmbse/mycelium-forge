// ------------------------------------------------------------------------------------------------
// <copyright file="UserService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using Microsoft.AspNetCore.Components.Authorization;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Scoped service that holds the identity, profile details, and assigned roles of the currently authenticated user.
    /// One instance per Blazor circuit ensures concurrent users are isolated.
    /// </summary>
    public class UserService : IUserService, IDisposable
    {
        /// <summary>
        /// The injected <see cref="AuthenticationStateProvider" /> used to read the current authentication state.
        /// </summary>
        private readonly AuthenticationStateProvider authenticationStateProvider;

        /// <summary>
        /// The injected <see cref="ILogger{UserService}" /> used for diagnostic logging.
        /// </summary>
        private readonly ILogger<UserService> logger;

        /// <summary>
        /// The injected <see cref="IUserContextResolver" /> used to resolve claims principals against the account store.
        /// </summary>
        private readonly IUserContextResolver userContextResolver;

        /// <summary>
        /// The application and domain roles the identity provider granted to the user.
        /// </summary>
        private IReadOnlyList<RoleKind> currentRoles;

        /// <summary>
        /// The underlying account entity of the currently authenticated user, if available.
        /// </summary>
        private IAccount currentUser;

        /// <summary>
        /// A value indicating whether the service has already been disposed.
        /// </summary>
        private bool disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="UserService" /> class in an unauthenticated state.
        /// </summary>
        /// <param name="userContextResolver">The injected <see cref="IUserContextResolver" />.</param>
        /// <param name="authenticationStateProvider">The injected <see cref="AuthenticationStateProvider" />.</param>
        /// <param name="logger">The injected <see cref="ILogger{UserService}" />.</param>
        public UserService(IUserContextResolver userContextResolver, AuthenticationStateProvider authenticationStateProvider, ILogger<UserService> logger)
        {
            this.userContextResolver = userContextResolver;
            this.authenticationStateProvider = authenticationStateProvider;
            this.logger = logger;
            this.ResetUserState();

            this.authenticationStateProvider.AuthenticationStateChanged += this.OnAuthenticationStateChanged;
        }

        /// <summary>
        /// Releases all managed and unmanaged resources.
        /// </summary>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Gets the current user account, optionally forcing a reload from the data source.
        /// </summary>
        /// <param name="forceLoad">The value indicating whether to force a reload.</param>
        /// <returns>A <see cref="Task{IAccount}" /> representing the asynchronous operation.</returns>
        public async Task<IAccount> GetCurrentUser(bool forceLoad = false)
        {
            // When force reload is requested, reset cached identity and roles so fresh authentication claims are parsed from the authentication state provider.
            if (forceLoad)
            {
                this.ResetUserState();
            }

            await this.TryPopulateUserFromAuthenticationStateAsync();
            return this.currentUser;
        }

        /// <summary>
        /// Gets the user context, which includes the account ID, username, and current roles of the authenticated user.
        /// </summary>
        /// <param name="forceLoad">The value indicating whether to force a reload.</param>
        /// <returns>A <see cref="Task{IUserContext}" /> representing the asynchronous operation.</returns>
        public async Task<IUserContext> GetUserContext(bool forceLoad = false)
        {
            var user = await this.GetCurrentUser(forceLoad);
            return UserContextResolver.BuildUserContext(user, this.currentRoles);
        }

        /// <summary>
        /// Releases unmanaged and - optionally - managed resources.
        /// </summary>
        /// <param name="disposing">
        /// <see langword="true" /> to release both managed and unmanaged resources; <see langword="false" /> to release only
        /// unmanaged resources.
        /// </param>
        protected virtual void Dispose(bool disposing)
        {
            if (this.disposed)
            {
                return;
            }

            if (disposing)
            {
                this.authenticationStateProvider.AuthenticationStateChanged -= this.OnAuthenticationStateChanged;
            }

            this.disposed = true;
        }

        /// <summary>
        /// Resets the cached user state and roles back to the anonymous default.
        /// </summary>
        private void ResetUserState()
        {
            this.currentUser = null;
            this.currentRoles = [RoleKind.Anonymous];
        }

        /// <summary>
        /// Resets cached user details when the authentication state changes.
        /// </summary>
        /// <param name="task">A task representing the updated authentication state.</param>
        private void OnAuthenticationStateChanged(Task<AuthenticationState> task)
        {
            this.ResetUserState();
        }

        /// <summary>
        /// Attempts to load the user identity and the roles granted by the identity provider from the authentication state
        /// provider.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task TryPopulateUserFromAuthenticationStateAsync()
        {
            if (this.currentUser != null)
            {
                return;
            }

            var authenticationState = await this.authenticationStateProvider.GetAuthenticationStateAsync();
            var resolvedResult = await this.userContextResolver.ResolveUserAsync(authenticationState.User, CancellationToken.None);

            if (resolvedResult.IsError)
            {
                this.logger.LogWarning("Unable to resolve authenticated user state due to a persistence failure.");
                return;
            }

            if (resolvedResult.Value.Account != null)
            {
                this.currentUser = resolvedResult.Value.Account;
                this.currentRoles = resolvedResult.Value.Roles;
            }
        }
    }
}
