// ------------------------------------------------------------------------------------------------
// <copyright file="IKeycloakSeedClient.cs" company="Starion Group S.A.">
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
    /// Defines user seeding and realm role assignment operations against the Keycloak Admin REST API for the one-shot
    /// bootstrap and development seeding commands.
    /// </summary>
    public interface IKeycloakSeedClient
    {
        /// <summary>
        /// Asynchronously checks whether a Keycloak user with the specified identifier exists in the configured realm.
        /// </summary>
        /// <param name="userId">The unique identifier of the Keycloak user.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{TValue}" /> containing <see langword="true" /> if the user exists,
        /// <see langword="false" /> if not found, or an error if the request failed.
        /// </returns>
        Task<ErrorOr<bool>> UserExistsAsync(Guid userId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously deletes all non-service-account users in the configured Keycloak realm across paginated batches.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the deletion succeeded.</returns>
        Task<ErrorOr<Success>> DeleteAllUsersAsync(CancellationToken cancellationToken = default);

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
        Task<ErrorOr<Success>> PartialImportUsersAsync(IEnumerable<object> users, bool overwriteExisting, CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously assigns the specified realm roles to a Keycloak user.
        /// </summary>
        /// <param name="userId">The unique identifier of the Keycloak user.</param>
        /// <param name="roleNames">The names of the realm roles to assign.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating whether the role assignment succeeded.</returns>
        Task<ErrorOr<Success>> AssignRealmRolesAsync(Guid userId, IEnumerable<string> roleNames, CancellationToken cancellationToken = default);
    }
}
