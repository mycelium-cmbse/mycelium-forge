// ------------------------------------------------------------------------------------------------
// <copyright file="IKeycloakUserSyncClient.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services.Keycloak
{
    using ErrorOr;

    /// <summary>
    /// Defines runtime user profile synchronization operations against the Keycloak Admin REST API using the dedicated
    /// least-privilege service account.
    /// </summary>
    public interface IKeycloakUserSyncClient
    {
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
        Task<ErrorOr<Success>> UpdateUserAsync(Guid userId, string firstName, string lastName, CancellationToken cancellationToken = default);
    }
}
