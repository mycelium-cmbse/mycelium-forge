// ------------------------------------------------------------------------------------------------
// <copyright file="AuthenticationConstants.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Defines OpenID Connect and Keycloak parameter, action, and claim name constants used across authentication and provisioning.
    /// </summary>
    public static class AuthenticationConstants
    {
        /// <summary>
        /// The OpenID Connect authorization parameter carrying a Keycloak application-initiated action (<c>kc_action</c>).
        /// </summary>
        public const string KeycloakActionParameter = "kc_action";

        /// <summary>
        /// The Keycloak <c>kc_action</c> value that initiates the self-service email update workflow.
        /// </summary>
        public const string UpdateEmailAction = "UPDATE_EMAIL";

        /// <summary>
        /// The value of the OpenID Connect <c>prompt</c> parameter that opens the identity provider registration form.
        /// </summary>
        public const string CreatePrompt = "create";

        /// <summary>
        /// The authentication properties item key recording when the cookie principal was last validated against Keycloak.
        /// </summary>
        public const string LastValidatedProperty = "last_validated";

        /// <summary>
        /// The claim type carrying the subject identifier of the user.
        /// </summary>
        public const string SubjectClaimType = "sub";

        /// <summary>
        /// The claim type carrying the preferred username issued by the identity provider.
        /// </summary>
        public const string PreferredUsernameClaimType = "preferred_username";

        /// <summary>
        /// The claim type carrying the email address of the user.
        /// </summary>
        public const string EmailClaimType = "email";

        /// <summary>
        /// The claim type carrying the given name of the user.
        /// </summary>
        public const string GivenNameClaimType = "given_name";

        /// <summary>
        /// The claim type carrying the family name of the user.
        /// </summary>
        public const string FamilyNameClaimType = "family_name";

        /// <summary>
        /// The claim type carrying the full display name of the user.
        /// </summary>
        public const string NameClaimType = "name";

        /// <summary>
        /// The claim type carrying the realm access of the user in the access token.
        /// </summary>
        public const string RealmAccessClaimType = "realm_access";

        /// <summary>
        /// The property of the realm access claim listing the realm roles.
        /// </summary>
        public const string RolesProperty = "roles";
    }
}
