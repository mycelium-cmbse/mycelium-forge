// ------------------------------------------------------------------------------------------------
// <copyright file="AuthModuleTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Api
{
    using Microsoft.AspNetCore.Authentication.OpenIdConnect;
    using Microsoft.AspNetCore.Http;
    using Microsoft.AspNetCore.Http.HttpResults;
    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Api;
    using Mycelium.Forge.Common;

    [TestFixture]
    public class AuthModuleTestFixture
    {
        [Test]
        public void VerifyUpdateEmail()
        {
            var disabledOptions = Options.Create(new AuthenticationOptions { AllowEmailChange = false });
            var enabledOptions = Options.Create(new AuthenticationOptions { AllowEmailChange = true });
            string[] expectedSchemes = [OpenIdConnectDefaults.AuthenticationScheme];

            // Case 1: AllowEmailChange disabled returns 403 Forbidden
            var forbiddenResult = AuthModule.UpdateEmail(PageRoutes.AccountSettings, disabledOptions);
            Assert.That((forbiddenResult as IStatusCodeHttpResult)?.StatusCode, Is.EqualTo(StatusCodes.Status403Forbidden));

            // Case 2: Null returnUrl falls back to AccountSettings with UPDATE_EMAIL action
            var nullReturnResult = AuthModule.UpdateEmail(null!, enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullReturnResult, Is.Not.Null);
                Assert.That(nullReturnResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.AccountSettings));
                Assert.That(nullReturnResult.Properties?.GetParameter<string>(AuthenticationConstants.KeycloakActionParameter), Is.EqualTo(AuthenticationConstants.UpdateEmailAction));
                Assert.That(nullReturnResult.AuthenticationSchemes, Is.EqualTo(expectedSchemes));
            }

            // Case 3: Empty returnUrl falls back to AccountSettings
            var emptyReturnResult = AuthModule.UpdateEmail(string.Empty, enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyReturnResult, Is.Not.Null);
                Assert.That(emptyReturnResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.AccountSettings));
            }

            // Case 4: Whitespace returnUrl falls back to AccountSettings
            var whitespaceReturnResult = AuthModule.UpdateEmail("   ", enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whitespaceReturnResult, Is.Not.Null);
                Assert.That(whitespaceReturnResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.AccountSettings));
            }

            // Case 5: Valid local returnUrl is preserved
            var validLocalResult = AuthModule.UpdateEmail(PageRoutes.Packages, enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(validLocalResult, Is.Not.Null);
                Assert.That(validLocalResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.Packages));
                Assert.That(validLocalResult.Properties?.GetParameter<string>(AuthenticationConstants.KeycloakActionParameter), Is.EqualTo(AuthenticationConstants.UpdateEmailAction));
                Assert.That(validLocalResult.AuthenticationSchemes, Is.EqualTo(expectedSchemes));
            }

            // Case 6: Relative local returnUrl without leading slash gets normalized
            var relativeLocalResult = AuthModule.UpdateEmail("packages", enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(relativeLocalResult, Is.Not.Null);
                Assert.That(relativeLocalResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.Packages));
            }

            // Case 7: Non-local returnUrl falls back to Home
            var nonLocalResult = AuthModule.UpdateEmail("https://evil.example/", enabledOptions) as ChallengeHttpResult;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nonLocalResult, Is.Not.Null);
                Assert.That(nonLocalResult!.Properties?.RedirectUri, Is.EqualTo(PageRoutes.Home));
                Assert.That(nonLocalResult.Properties?.GetParameter<string>(AuthenticationConstants.KeycloakActionParameter), Is.EqualTo(AuthenticationConstants.UpdateEmailAction));
                Assert.That(nonLocalResult.AuthenticationSchemes, Is.EqualTo(expectedSchemes));
            }
        }
    }
}
