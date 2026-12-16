// ------------------------------------------------------------------------------------------------
// <copyright file="AuthModule.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Api
{
    using System.Diagnostics.CodeAnalysis;

    using Carter;

    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.Cookies;
    using Microsoft.AspNetCore.Authentication.OpenIdConnect;
    using Microsoft.AspNetCore.Mvc;
    using Microsoft.Extensions.Options;
    using Microsoft.IdentityModel.Protocols.OpenIdConnect;

    using Mycelium.Forge.Common;

    using AuthenticationOptions = Mycelium.Forge.Common.AuthenticationOptions;

    /// <summary>
    /// Routes the endpoints that start and end the OpenID Connect session. The identity provider callbacks
    /// (<c>/signin-oidc</c>, <c>/signout-callback-oidc</c>) are served by the authentication middleware itself.
    /// </summary>
    public sealed class AuthModule : ICarterModule
    {
        /// <summary>
        /// Registers the sign-in, sign-up, sign-out and email update endpoints on the supplied route builder.
        /// </summary>
        /// <param name="app">The endpoint route builder the routes are registered on.</param>
        [ExcludeFromCodeCoverage]
        public void AddRoutes(IEndpointRouteBuilder app)
        {
            app.MapGet(PageRoutes.Login, ([FromQuery(Name = UrlParameterNames.ReturnUrl)] string returnUrl) => Results.Challenge(CreateProperties(returnUrl), [OpenIdConnectDefaults.AuthenticationScheme])).WithName("AuthLogin");

            app.MapGet(PageRoutes.SignUp, ([FromQuery(Name = UrlParameterNames.ReturnUrl)] string returnUrl) =>
            {
                var properties = CreateProperties(returnUrl);
                properties.SetParameter(OpenIdConnectParameterNames.Prompt, AuthenticationConstants.CreatePrompt);

                return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
            }).WithName("AuthSignUp");

            app.MapGet(PageRoutes.Logout, () => Results.SignOut(CreateProperties(PageRoutes.Home), [CookieAuthenticationDefaults.AuthenticationScheme, OpenIdConnectDefaults.AuthenticationScheme])).WithName("AuthLogout");

            app.MapGet(PageRoutes.UpdateEmail, UpdateEmail).RequireAuthorization().WithName("AuthUpdateEmail");
        }

        /// <summary>
        /// Initiates the Keycloak <c>UPDATE_EMAIL</c> application-initiated action when self-service email change is enabled.
        /// </summary>
        /// <param name="returnUrl">
        /// The requested local return URL, falling back to <see cref="PageRoutes.AccountSettings" /> when
        /// omitted.
        /// </param>
        /// <param name="authenticationOptions">The injected <see cref="Mycelium.Forge.Common.AuthenticationOptions" />.</param>
        /// <returns>
        /// A 403 Forbidden result when self-service email change is disabled; otherwise an OpenID Connect challenge
        /// configured with the <c>UPDATE_EMAIL</c> action parameter.
        /// </returns>
        public static IResult UpdateEmail([FromQuery(Name = UrlParameterNames.ReturnUrl)] string returnUrl, IOptions<AuthenticationOptions> authenticationOptions)
        {
            if (!authenticationOptions.Value.AllowEmailChange)
            {
                return Results.StatusCode(StatusCodes.Status403Forbidden);
            }

            var properties = CreateProperties(string.IsNullOrWhiteSpace(returnUrl) ? PageRoutes.AccountSettings : returnUrl);
            properties.SetParameter(AuthenticationConstants.KeycloakActionParameter, AuthenticationConstants.UpdateEmailAction);

            return Results.Challenge(properties, [OpenIdConnectDefaults.AuthenticationScheme]);
        }

        /// <summary>
        /// Creates the authentication properties redirecting back to a validated local URL.
        /// </summary>
        /// <param name="returnUrl">The requested return URL, which falls back to the home page unless it is local.</param>
        /// <returns>The <see cref="AuthenticationProperties" /> to pass to the authentication handlers.</returns>
        private static AuthenticationProperties CreateProperties(string returnUrl)
        {
            var safeUrl = returnUrl.GetSafeReturnUrl();
            var redirectUri = safeUrl.StartsWith('/') ? safeUrl : $"/{safeUrl}";

            return new AuthenticationProperties { RedirectUri = redirectUri };
        }
    }
}
