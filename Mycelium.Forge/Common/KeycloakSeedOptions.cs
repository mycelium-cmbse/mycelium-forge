// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSeedOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Represents the configuration settings for authenticating and seeding users into Keycloak via the master
    /// administrator account, bound from the <see cref="SectionName" /> section of the application settings.
    /// </summary>
    public class KeycloakSeedOptions : IOptionsSection
    {
        /// <summary>
        /// Gets the name of the configuration section holding the Keycloak seeding settings.
        /// </summary>
        public static string SectionName => "Keycloak";

        /// <summary>
        /// Gets or sets the base URL of the Keycloak server.
        /// </summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the realm the users are seeded in.
        /// </summary>
        public string Realm { get; set; } = "forge";

        /// <summary>
        /// Gets or sets the username of the Keycloak master administrator used during seeding.
        /// </summary>
        public string AdminUsername { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password of the Keycloak master administrator used during seeding.
        /// </summary>
        public string AdminPassword { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the password given to every seeded development user.
        /// </summary>
        public string SeedUserPassword { get; set; } = "admin";
    }
}
