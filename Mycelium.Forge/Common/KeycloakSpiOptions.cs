// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSpiOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    using System.Security.Cryptography;
    using System.Text;

    /// <summary>
    /// Settings of the Forge Keycloak extension that calls back into Forge, bound from the
    /// <see cref="SectionName" /> section of the application settings.
    /// </summary>
    public class KeycloakSpiOptions : IOptionsSection
    {
        /// <summary>
        /// The name of the request header carrying the <see cref="ApiKey" />.
        /// </summary>
        public const string ApiKeyHeaderName = "X-Forge-Api-Key";

        /// <summary>
        /// Gets the name of the configuration section holding the Keycloak extension settings.
        /// </summary>
        public static string SectionName => "KeycloakSpi";

        /// <summary>
        /// Gets or sets the shared API key the Keycloak extension presents to the Forge HTTP API. When empty, the
        /// endpoints that require it are disabled.
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>
        /// Validates the presented API key against <see cref="ApiKey" /> in constant time.
        /// </summary>
        /// <param name="presentedApiKey">The API key presented by the caller.</param>
        /// <returns><see langword="true" /> when both keys are non-empty and equal; otherwise <see langword="false" />.</returns>
        public bool IsApiKeyValid(string presentedApiKey)
        {
            if (string.IsNullOrEmpty(this.ApiKey) || string.IsNullOrEmpty(presentedApiKey))
            {
                return false;
            }

            var presented = SHA256.HashData(Encoding.UTF8.GetBytes(presentedApiKey));
            var configured = SHA256.HashData(Encoding.UTF8.GetBytes(this.ApiKey));

            return CryptographicOperations.FixedTimeEquals(presented, configured);
        }
    }
}
