// ------------------------------------------------------------------------------------------------
// <copyright file="IUserService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using System.Security.Claims;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Provides access to the identity, profile details, and assigned roles of the currently authenticated user within the
    /// scope of a Blazor circuit or HTTP request.
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// Gets the current user account, optionally forcing a reload from the data source.
        /// </summary>
        /// <param name="forceLoad">The value indicating whether to force a reload.</param>
        /// <returns>A <see cref="Task{IAccount}" /> representing the asynchronous operation.</returns>
        Task<IAccount> GetCurrentUser(bool forceLoad = false);

        /// <summary>
        /// Gets the user context, which includes the account ID, username, and current roles of the authenticated user.
        /// </summary>
        /// <param name="forceLoad">The value indicating whether to force a reload.</param>
        /// <returns>A <see cref="Task{IUserContext}" /> representing the asynchronous operation.</returns>
        Task<IUserContext> GetUserContext(bool forceLoad = false);

        /// <summary>
        /// Gets the user context for the supplied <see cref="ClaimsPrincipal" />, suitable for HTTP endpoints outside a Blazor
        /// circuit.
        /// </summary>
        /// <param name="principal">The claims principal representing the current HTTP request user.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A <see cref="Task{IUserContext}" /> representing the asynchronous operation.</returns>
        Task<IUserContext> GetUserContext(ClaimsPrincipal principal, CancellationToken token = default);
    }
}
