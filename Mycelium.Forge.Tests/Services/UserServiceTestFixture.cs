// ------------------------------------------------------------------------------------------------
// <copyright file="UserServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Services
{
    using System;
    using System.Collections.Generic;
    using System.Security.Claims;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Services;
    using Mycelium.Forge.Tests.TestHelpers;

    [TestFixture]
    public class UserServiceTestFixture
    {
        private Mock<IUserContextResolver> userContextResolverMock;
        private TestAuthenticationStateProvider authenticationStateProvider;
        private Mock<ILogger<UserService>> loggerMock;
        private UserService userService;
        private Account primaryAccount;
        private Account secondaryAccount;

        [SetUp]
        public void SetUp()
        {
            this.userContextResolverMock = new Mock<IUserContextResolver>();
            this.authenticationStateProvider = new TestAuthenticationStateProvider();
            this.loggerMock = new Mock<ILogger<UserService>>();

            this.primaryAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331601"),
                Name = "R. André",
                ShortName = "r-andre",
                Email = "regis.andre@starion.eu",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            this.secondaryAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331602"),
                Name = "S. Kramer",
                ShortName = "s-kramer",
                Email = "stefan.kramer@starion.eu",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(It.Is<ClaimsPrincipal>(principal => principal.Identity == null || !principal.Identity.IsAuthenticated), It.IsAny<CancellationToken>()))
                .ReturnsAsync((null!, [RoleKind.Anonymous]));

            this.userService = new UserService(this.userContextResolverMock.Object, this.authenticationStateProvider, this.loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            this.userService.Dispose();
        }

        [Test]
        public async Task VerifyGetCurrentUser()
        {
            var initialUser = await this.userService.GetCurrentUser();
            Assert.That(initialUser, Is.Null);

            var primaryPrincipal = CreatePrincipal(this.primaryAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(primaryPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((this.primaryAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(primaryPrincipal);

            var user = await this.userService.GetCurrentUser();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(user, Is.Not.Null);
                Assert.That(user.Id, Is.EqualTo(this.primaryAccount.Id));
                Assert.That(user.Name, Is.EqualTo(this.primaryAccount.Name));
                Assert.That(user.ShortName, Is.EqualTo(this.primaryAccount.ShortName));
            }

            // Cached hit does not re-invoke resolver when forceLoad is false
            var cachedUser = await this.userService.GetCurrentUser();
            Assert.That(cachedUser, Is.SameAs(user));
            this.userContextResolverMock.Verify(resolver => resolver.ResolveUserAsync(primaryPrincipal, It.IsAny<CancellationToken>()), Times.Once);

            // Force load reloads from resolver
            var secondaryPrincipal = CreatePrincipal(this.secondaryAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(secondaryPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((this.secondaryAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(secondaryPrincipal);

            var secondaryUser = await this.userService.GetCurrentUser(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(secondaryUser, Is.Not.Null);
                Assert.That(secondaryUser.Id, Is.EqualTo(this.secondaryAccount.Id));
                Assert.That(secondaryUser.Name, Is.EqualTo(this.secondaryAccount.Name));
                Assert.That(secondaryUser.ShortName, Is.EqualTo(this.secondaryAccount.ShortName));
            }

            // Persistence failure falls back to anonymous (null)
            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(secondaryPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Error.Failure());

            var failedUser = await this.userService.GetCurrentUser(true);
            Assert.That(failedUser, Is.Null);
        }

        [Test]
        public async Task VerifyGetUserContext()
        {
            var anonContext = await this.userService.GetUserContext();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anonContext.AccountId, Is.Null);
                Assert.That(anonContext.Username, Is.EqualTo("anonymous"));
                Assert.That(anonContext.IsAuthenticated, Is.False);
            }

            var primaryPrincipal = CreatePrincipal(this.primaryAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(primaryPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((this.primaryAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(primaryPrincipal);

            var userContext = await this.userService.GetUserContext();
            var userContextForceLoaded = await this.userService.GetUserContext(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(userContext, Is.Not.Null);
                Assert.That(userContext.AccountId, Is.EqualTo(this.primaryAccount.Id));
                Assert.That(userContext.Username, Is.EqualTo(this.primaryAccount.ShortName));
                Assert.That(userContext.IsAuthenticated, Is.True);
                Assert.That(userContextForceLoaded.AccountId, Is.EqualTo(this.primaryAccount.Id));
            }
        }

        [Test]
        public async Task VerifyOnAuthenticationStateChanged()
        {
            var primaryPrincipal = CreatePrincipal(this.primaryAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(primaryPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((this.primaryAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(primaryPrincipal);

            var user = await this.userService.GetCurrentUser();
            Assert.That(user, Is.Not.Null);

            this.authenticationStateProvider.SetAuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));

            var unauthenticatedUser = await this.userService.GetCurrentUser();
            var userContext = await this.userService.GetUserContext();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthenticatedUser, Is.Null);
                Assert.That(userContext.IsAuthenticated, Is.False);
                Assert.That(userContext.AccountId, Is.Null);
            }
        }

        private static ClaimsPrincipal CreatePrincipal(Guid userId, RoleKind role)
        {
            List<Claim> claims =
            [
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Role, role.ToString())
            ];

            var identity = new ClaimsIdentity(claims, "AuthenticationTypes.Federation");
            return new ClaimsPrincipal(identity);
        }
    }
}
