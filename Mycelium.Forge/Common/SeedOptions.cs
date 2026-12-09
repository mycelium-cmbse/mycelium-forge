// ------------------------------------------------------------------------------------------------
// <copyright file="SeedOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Represents configuration settings for database and Keycloak seed data files,
    /// bound from the <see cref="SectionName" /> section of the application settings.
    /// </summary>
    /// <remarks>
    /// Default resource paths are defined exclusively on <see cref="SeedOptions" /> following the repository options
    /// convention; explicitly configuring an empty or whitespace path fails fast in <see cref="SeedDataProvider" />.
    /// </remarks>
    public class SeedOptions : IOptionsSection
    {
        /// <summary>
        /// The default base directory containing seed resource files.
        /// </summary>
        private static readonly string DefaultBasePath = Path.Combine("Data", "Resources");

        /// <summary>
        /// Gets the name of the configuration section holding the seed data settings.
        /// </summary>
        public static string SectionName => "Seed";

        /// <summary>
        /// Gets or sets the path to the reference seed data JSON file.
        /// </summary>
        public string ReferenceFilePath { get; set; } = Path.Combine(DefaultBasePath, "seed-reference.json");

        /// <summary>
        /// Gets or sets the path to the development seed data JSON file.
        /// </summary>
        public string DevFilePath { get; set; } = Path.Combine(DefaultBasePath, "seed-dev.json");

        /// <summary>
        /// Gets or sets the path to the development account role mappings JSON file.
        /// </summary>
        public string RolesFilePath { get; set; } = Path.Combine(DefaultBasePath, "seed-roles.json");

        /// <summary>
        /// Gets or sets the path to the development seed artifact archive file.
        /// </summary>
        public string ArtifactFilePath { get; set; } = Path.Combine(DefaultBasePath, "seed_model.kpar");
    }
}
