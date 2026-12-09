// ------------------------------------------------------------------------------------------------
// <copyright file="AuthenticationServiceCollectionExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using System.Globalization;
    using System.Security.Claims;
    using System.Text.Json;

    using Microsoft.AspNetCore.Authentication;
    using Microsoft.AspNetCore.Authentication.Cookies;
    using Microsoft.AspNetCore.Authentication.OpenIdConnect;
    using Microsoft.IdentityModel.JsonWebTokens;
    using Microsoft.IdentityModel.Protocols.OpenIdConnect;
    using Microsoft.IdentityModel.Tokens;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Extensions;
    using Mycelium.Forge.Services;

    using AuthenticationOptions = Mycelium.Forge.Common.AuthenticationOptions;

    /// <summary>
    /// Provides extension methods registering OpenID Connect interactive authentication (F1-01, SSS-FG-AUTH-S1A).
    /// </summary>
    public static class AuthenticationServiceCollectionExtensions
    {
        /// <summary>
        /// The minimum interval between periodic Keycloak email reconciliation checks in <see cref="OnValidatePrincipal" />.
        /// </summary>
        private static readonly TimeSpan PrincipalValidationInterval = TimeSpan.FromMinutes(1);

        /// <summary>
        /// Adds the realm roles of the access token to the signed-in identity and provisions or reconciles the Forge account
        /// of the user on sign-in.
        /// </summary>
        /// <remarks>
        /// The ID token does not carry the realm roles, the access token does. Roles unknown to <see cref="RoleKind" /> are
        /// ignored. Periodic reconciliation against Keycloak is handled by <see cref="OnValidatePrincipal" />.
        /// </remarks>
        /// <param name="context">The <see cref="TokenValidatedContext" /> of the sign-in.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        public static async Task OnTokenValidated(TokenValidatedContext context)
        {
            if (context.Principal?.Identity is not ClaimsIdentity identity)
            {
                context.Fail("The validated token principal has no claims identity.");
                return;
            }

            foreach (var role in ReadRealmRoles(context.TokenEndpointResponse?.AccessToken))
            {
                identity.AddClaim(new Claim(ClaimTypes.Role, role.ToString()));
            }

            var provisioner = context.HttpContext.RequestServices.GetRequiredService<IAccountProvisioner>();
            var result = await provisioner.ProvisionAsync(context.Principal, context.HttpContext.RequestAborted);

            if (result.IsError)
            {
                context.Fail(string.Join(", ", result.Errors.Select(error => error.Description)));
            }
        }

        /// <summary>
        /// Forwards custom Keycloak application-initiated action parameters from <see cref="Microsoft.AspNetCore.Authentication.AuthenticationProperties" />
        /// onto the OpenID Connect authorization redirect message.
        /// </summary>
        /// <param name="context">The <see cref="RedirectContext" /> for the identity provider redirect.</param>
        /// <returns>A completed <see cref="Task" />.</returns>
        public static Task OnRedirectToIdentityProvider(RedirectContext context)
        {
            if (context.Properties.Parameters.TryGetValue(AuthenticationConstants.KeycloakActionParameter, out var action) &&
                action is string actionValue &&
                !string.IsNullOrWhiteSpace(actionValue))
            {
                context.ProtocolMessage.SetParameter(AuthenticationConstants.KeycloakActionParameter, actionValue);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Periodically reconciles the signed-in cookie principal's email claim and Forge account record against Keycloak.
        /// </summary>
        /// <param name="context">The <see cref="CookieValidatePrincipalContext" /> of the current request.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous validation operation.</returns>
        public static async Task OnValidatePrincipal(CookieValidatePrincipalContext context)
        {
            if (context.Principal?.Identity is not ClaimsIdentity { IsAuthenticated: true } identity)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow;

            if (TryGetLastValidatedUtc(context.Properties, out var lastValidated) && now - lastValidated < PrincipalValidationInterval)
            {
                return;
            }

            var subject = context.Principal.FindFirstValue(AuthenticationConstants.SubjectClaimType) ?? context.Principal.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!Guid.TryParse(subject, out var userId))
            {
                return;
            }

            var keycloakAdminClient = context.HttpContext.RequestServices.GetService<IKeycloakAdminClient>();

            context.Properties.Items[AuthenticationConstants.LastValidatedProperty] = now.ToString("O", CultureInfo.InvariantCulture);
            context.ShouldRenew = true;

            var emailResult = await keycloakAdminClient.GetUserEmailAsync(userId, context.HttpContext.RequestAborted);

            if (emailResult.IsError || string.IsNullOrWhiteSpace(emailResult.Value))
            {
                if (emailResult.IsError)
                {
                    var logger = context.HttpContext.RequestServices.GetService<ILoggerFactory>()?.CreateLogger(typeof(AuthenticationServiceCollectionExtensions));
                    logger?.LogWarning("Failed to reconcile principal email from Keycloak for user {UserId}: {Errors}", userId, emailResult.Errors.ToJoinedDescriptions());
                }

                return;
            }

            var normalizedEmail = emailResult.Value.Trim().ToLowerInvariant();
            var currentEmail = context.Principal.FindFirstValue(AuthenticationConstants.EmailClaimType) ?? context.Principal.FindFirstValue(ClaimTypes.Email);

            if (string.Equals(currentEmail, normalizedEmail, StringComparison.Ordinal))
            {
                return;
            }

            var existingEmailClaims = identity.Claims
                .Where(claim => claim.Type is AuthenticationConstants.EmailClaimType or ClaimTypes.Email)
                .ToList();

            foreach (var claim in existingEmailClaims)
            {
                identity.RemoveClaim(claim);
            }

            identity.AddClaim(new Claim(AuthenticationConstants.EmailClaimType, normalizedEmail));

            var provisioner = context.HttpContext.RequestServices.GetService<IAccountProvisioner>();
            await provisioner.ProvisionAsync(context.Principal, context.HttpContext.RequestAborted);
        }

        /// <summary>
        /// Adds the Forge authentication services to the specified <see cref="IServiceCollection" />.
        /// </summary>
        /// <param name="services">The <see cref="IServiceCollection" /> to configure.</param>
        extension(IServiceCollection services)
        {
            /// <summary>
            /// Registers cookie sessions backed by OpenID Connect sign-in against the configured identity provider. Switching
            /// provider is a configuration change only (<c>Authentication:Authority</c>, <c>ClientId</c>, <c>ClientSecret</c>).
            /// </summary>
            /// <param name="configuration">The application configuration.</param>
            /// <returns>The configured <see cref="IServiceCollection" /> instance.</returns>
            public IServiceCollection AddForgeAuthentication(IConfiguration configuration)
            {
                var authenticationSection = configuration.GetSection(AuthenticationOptions.SectionName);
                var authenticationOptions = authenticationSection.Get<AuthenticationOptions>() ?? new AuthenticationOptions();
                var securePolicy = authenticationOptions.RequireHttpsMetadata ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;

                services.Configure<AuthenticationOptions>(authenticationSection);

                services.AddAuthentication(options =>
                    {
                        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
                        options.DefaultChallengeScheme = OpenIdConnectDefaults.AuthenticationScheme;
                    })
                    .AddCookie(CookieAuthenticationDefaults.AuthenticationScheme, options =>
                    {
                        options.LoginPath = PageRoutes.Login;
                        options.LogoutPath = PageRoutes.Logout;
                        options.ExpireTimeSpan = TimeSpan.FromDays(7);
                        options.SlidingExpiration = true;
                        options.Cookie.SecurePolicy = securePolicy;
                        options.Events.OnValidatePrincipal = OnValidatePrincipal;
                    })
                    .AddOpenIdConnect(OpenIdConnectDefaults.AuthenticationScheme, options =>
                    {
                        options.MapInboundClaims = false;
                        options.Authority = authenticationOptions.Authority;
                        options.MetadataAddress = authenticationOptions.MetadataAddress;
                        options.ClientId = authenticationOptions.ClientId;
                        options.ClientSecret = authenticationOptions.ClientSecret;
                        options.RequireHttpsMetadata = authenticationOptions.RequireHttpsMetadata;
                        options.ResponseType = OpenIdConnectResponseType.Code;
                        options.ResponseMode = OpenIdConnectResponseMode.Query;
                        options.UsePkce = true;
                        options.SaveTokens = true;
                        options.GetClaimsFromUserInfoEndpoint = true;

                        options.Scope.Clear();
                        options.Scope.Add("openid");
                        options.Scope.Add("profile");
                        options.Scope.Add("email");

                        options.TokenValidationParameters = new TokenValidationParameters
                        {
                            NameClaimType = AuthenticationConstants.PreferredUsernameClaimType,
                            RoleClaimType = ClaimTypes.Role
                        };

                        options.CorrelationCookie.SameSite = SameSiteMode.Lax;
                        options.CorrelationCookie.SecurePolicy = securePolicy;
                        options.NonceCookie.SameSite = SameSiteMode.Lax;
                        options.NonceCookie.SecurePolicy = securePolicy;

                        options.Events.OnRedirectToIdentityProvider = OnRedirectToIdentityProvider;
                        options.Events.OnTokenValidated = OnTokenValidated;

                        options.Events.OnRemoteFailure = context =>
                        {
                            context.Response.Redirect(PageRoutes.Home);
                            context.HandleResponse();
                            return Task.CompletedTask;
                        };
                    });

                services.AddScoped<IAccountProvisioner, AccountProvisioner>();

                return services;
            }
        }

        /// <summary>
        /// Reads the timestamp of the last principal validation from the authentication properties, falling back to the cookie issue time.
        /// </summary>
        /// <param name="properties">The authentication properties stored with the cookie.</param>
        /// <param name="lastValidatedUtc">When this method returns, contains the parsed UTC timestamp if available.</param>
        /// <returns><see langword="true" /> if a valid timestamp was resolved; otherwise, <see langword="false" />.</returns>
        private static bool TryGetLastValidatedUtc(AuthenticationProperties properties, out DateTimeOffset lastValidatedUtc)
        {
            if (properties.Items.TryGetValue(AuthenticationConstants.LastValidatedProperty, out var rawTimestamp) &&
                DateTimeOffset.TryParse(rawTimestamp, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out lastValidatedUtc))
            {
                return true;
            }

            if (properties.IssuedUtc.HasValue)
            {
                lastValidatedUtc = properties.IssuedUtc.Value;
                return true;
            }

            lastValidatedUtc = default;
            return false;
        }

        /// <summary>
        /// Reads the Forge roles from the <c>realm_access</c> claim of an access token.
        /// </summary>
        /// <param name="accessToken">The access token issued by the identity provider.</param>
        /// <returns>The distinct <see cref="RoleKind" /> values the token grants.</returns>
        private static IEnumerable<RoleKind> ReadRealmRoles(string accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                return [];
            }

            var token = new JsonWebTokenHandler().ReadJsonWebToken(accessToken);

            if (!token.TryGetPayloadValue<JsonElement>(AuthenticationConstants.RealmAccessClaimType, out var realmAccess) ||
                !realmAccess.TryGetProperty(AuthenticationConstants.RolesProperty, out var roles) ||
                roles.ValueKind != JsonValueKind.Array)
            {
                return [];
            }

            return roles.EnumerateArray()
                .Select(role => Enum.TryParse<RoleKind>(role.GetString(), out var kind) ? kind : (RoleKind?)null)
                .Where(role => role.HasValue)
                .Select(role => role.Value)
                .Distinct();
        }
    }
}
