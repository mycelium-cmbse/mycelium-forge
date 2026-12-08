// ------------------------------------------------------------------------------------------------
// <copyright file="IDatabaseSeeder.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Data
{
    /// <summary>
    /// Defines operations for seeding baseline and development data into the backing database.
    /// </summary>
    public interface IDatabaseSeeder
    {
        /// <summary>
        /// Asynchronously seeds baseline platform and reference data idempotently without resetting the database.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token to abort the seeding operation.</param>
        /// <returns>
        /// A task representing the asynchronous operation, resolving to <see langword="true" /> if seeding
        /// completed successfully; otherwise <see langword="false" />.
        /// </returns>
        Task<bool> SeedAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Asynchronously drops existing schema, applies migrations, uploads the seed artifact, and seeds baseline and
        /// development entities.
        /// </summary>
        /// <param name="cancellationToken">The cancellation token to abort the seeding operation.</param>
        /// <returns>
        /// A task representing the asynchronous operation, resolving to <see langword="true" /> if seeding
        /// completed successfully; otherwise <see langword="false" />.
        /// </returns>
        Task<bool> SeedDevAsync(CancellationToken cancellationToken = default);
    }
}
