// ------------------------------------------------------------------------------------------------
// <copyright file="BootstrapAdminOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Represents the configuration settings for the initial bootstrap platform administrator account,
    /// bound from the <see cref="SectionName" /> section of the application settings.
    /// </summary>
    public class BootstrapAdminOptions : IOptionsSection
    {
        /// <summary>
        /// Gets the name of the configuration section holding the bootstrap administrator settings.
        /// </summary>
        public static string SectionName => "BootstrapAdmin";

        /// <summary>
        /// Gets or sets the short name of the bootstrap administrator account.
        /// </summary>
        public string ShortName { get; set; } = "forge-admin";

        /// <summary>
        /// Gets or sets the display name of the bootstrap administrator account.
        /// </summary>
        public string Name { get; set; } = "Forge Administrator";

        /// <summary>
        /// Gets or sets the email address of the bootstrap administrator account.
        /// </summary>
        public string Email { get; set; } = "admin@forge.local";

        /// <summary>
        /// Gets or sets the password for the bootstrap administrator account.
        /// </summary>
        public string Password { get; set; } = string.Empty;
    }
}
