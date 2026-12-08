// ------------------------------------------------------------------------------------------------
// <copyright file="ISeedDataProvider.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Data
{
    /// <summary>
    /// Provides access to deserialized reference and development seed data entities and the configured seed artifact
    /// file path.
    /// </summary>
    public interface ISeedDataProvider
    {
        /// <summary>
        /// Gets the loaded reference <see cref="SeedData" /> entities (countries, package types, and licenses).
        /// </summary>
        /// <returns>The reference <see cref="SeedData" /> instance.</returns>
        SeedData GetReferenceData();

        /// <summary>
        /// Gets the loaded development <see cref="SeedData" /> entities combined with reference data.
        /// </summary>
        /// <returns>The development <see cref="SeedData" /> instance.</returns>
        SeedData GetDevSeedData();

        /// <summary>
        /// Gets the resolved path on disk to the seed artifact archive file.
        /// </summary>
        /// <returns>The resolved seed artifact file path.</returns>
        string GetArtifactFilePath();
    }
}
