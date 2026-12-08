// ------------------------------------------------------------------------------------------------
// <copyright file="IKeycloakUserSeeder.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Data
{
    /// <summary>
    /// Defines the seeding of baseline and development users into Forge's Keycloak.
    /// </summary>
    public interface IKeycloakUserSeeder
    {
        /// <summary>
        /// Asynchronously seeds the baseline bootstrap administrator user into Keycloak idempotently without removing
        /// existing users.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token to abort the seeding operation.</param>
        /// <returns>
        /// A task representing the asynchronous operation, resolving to <see langword="true" /> if seeding completed
        /// successfully; otherwise <see langword="false" />.
        /// </returns>
        Task<bool> SeedAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously replaces all Keycloak users with the development sample accounts, assigning their configured realm
        /// roles.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token to abort the seeding operation.</param>
        /// <returns>
        /// A task representing the asynchronous operation, resolving to <see langword="true" /> if seeding completed
        /// successfully; otherwise <see langword="false" />.
        /// </returns>
        Task<bool> SeedDevAsync(CancellationToken cancellationToken = default);
    }
}
