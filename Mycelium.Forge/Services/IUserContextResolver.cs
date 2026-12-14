// ------------------------------------------------------------------------------------------------
// <copyright file="IUserContextResolver.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using System.Security.Claims;

    using ErrorOr;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Resolves authenticated <see cref="ClaimsPrincipal" /> identities into domain <see cref="IAccount" /> and
    /// <see cref="IUserContext" /> instances.
    /// </summary>
    public interface IUserContextResolver
    {
        /// <summary>
        /// Asynchronously resolves the <see cref="IAccount" /> and granted <see cref="RoleKind" /> roles for the supplied
        /// <see cref="ClaimsPrincipal" />.
        /// </summary>
        /// <param name="principal">The claims principal to inspect.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{TValue}" /> containing the resolved <see cref="IAccount" /> (or <see langword="null" /> when
        /// unauthenticated) and the granted roles, or an error if account persistence fails.
        /// </returns>
        Task<ErrorOr<(IAccount Account, IReadOnlyList<RoleKind> Roles)>> ResolveUserAsync(ClaimsPrincipal principal, CancellationToken token = default);

        /// <summary>
        /// Asynchronously resolves an <see cref="IUserContext" /> for the supplied <see cref="ClaimsPrincipal" />.
        /// </summary>
        /// <param name="principal">The claims principal representing the current user.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{IUserContext}" /> containing the resolved user context (or anonymous when unauthenticated), or an
        /// error if account persistence fails.
        /// </returns>
        Task<ErrorOr<IUserContext>> ResolveUserContextAsync(ClaimsPrincipal principal, CancellationToken token = default);
    }
}
