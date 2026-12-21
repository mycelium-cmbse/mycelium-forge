// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSyncOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Represents the configuration settings for authenticating and communicating with the Keycloak Admin REST API
    /// using the runtime service-account client, bound from the <see cref="SectionName" /> section of the application
    /// settings.
    /// </summary>
    public class KeycloakSyncOptions : IOptionsSection
    {
        /// <summary>
        /// Gets the name of the configuration section holding the Keycloak synchronization settings.
        /// </summary>
        public static string SectionName => "Keycloak";

        /// <summary>
        /// Gets or sets the base URL of the Keycloak server.
        /// </summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the name of the Keycloak realm whose users are synchronized.
        /// </summary>
        public string Realm { get; set; } = "forge";

        /// <summary>
        /// Gets or sets the client identifier of the confidential service-account client used for runtime user synchronization.
        /// </summary>
        public string ClientId { get; set; } = "forge-sync";

        /// <summary>
        /// Gets or sets the client secret of the confidential service-account client used for runtime user synchronization.
        /// </summary>
        public string ClientSecret { get; set; } = string.Empty;
    }
}
