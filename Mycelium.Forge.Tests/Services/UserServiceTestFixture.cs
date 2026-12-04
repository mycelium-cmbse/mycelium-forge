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
    using Mycelium.Forge.Data;
    using Mycelium.Forge.Services;
    using Mycelium.Forge.Tests.TestHelpers;

    [TestFixture]
    public class UserServiceTestFixture
    {
        private Mock<IUserContextResolver> userContextResolverMock;
        private TestAuthenticationStateProvider authenticationStateProvider;
        private Mock<ILogger<UserService>> loggerMock;
        private UserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userContextResolverMock = new Mock<IUserContextResolver>();
            this.authenticationStateProvider = new TestAuthenticationStateProvider();
            this.loggerMock = new Mock<ILogger<UserService>>();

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

            var regisPrincipal = CreatePrincipal(SeedData.RegisAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(regisPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((SeedData.RegisAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(regisPrincipal);

            var user = await this.userService.GetCurrentUser();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(user, Is.Not.Null);
                Assert.That(user.Id, Is.EqualTo(SeedData.RegisAccount.Id));
                Assert.That(user.Name, Is.EqualTo(SeedData.RegisAccount.Name));
                Assert.That(user.ShortName, Is.EqualTo(SeedData.RegisAccount.ShortName));
            }

            // Cached hit does not re-invoke resolver when forceLoad is false
            var cachedUser = await this.userService.GetCurrentUser();
            Assert.That(cachedUser, Is.SameAs(user));
            this.userContextResolverMock.Verify(resolver => resolver.ResolveUserAsync(regisPrincipal, It.IsAny<CancellationToken>()), Times.Once);

            // Force load reloads from resolver
            var stefanPrincipal = CreatePrincipal(SeedData.StefanAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(stefanPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((SeedData.StefanAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(stefanPrincipal);

            var stefanUser = await this.userService.GetCurrentUser(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(stefanUser, Is.Not.Null);
                Assert.That(stefanUser.Id, Is.EqualTo(SeedData.StefanAccount.Id));
                Assert.That(stefanUser.Name, Is.EqualTo(SeedData.StefanAccount.Name));
                Assert.That(stefanUser.ShortName, Is.EqualTo(SeedData.StefanAccount.ShortName));
            }

            // Persistence failure falls back to anonymous (null)
            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(stefanPrincipal, It.IsAny<CancellationToken>()))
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

            var regisPrincipal = CreatePrincipal(SeedData.RegisAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(regisPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((SeedData.RegisAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(regisPrincipal);

            var userContext = await this.userService.GetUserContext();
            var userContextForceLoaded = await this.userService.GetUserContext(true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(userContext, Is.Not.Null);
                Assert.That(userContext.AccountId, Is.EqualTo(SeedData.RegisAccount.Id));
                Assert.That(userContext.Username, Is.EqualTo(SeedData.RegisAccount.ShortName));
                Assert.That(userContext.IsAuthenticated, Is.True);
                Assert.That(userContextForceLoaded.AccountId, Is.EqualTo(SeedData.RegisAccount.Id));
            }
        }

        [Test]
        public async Task VerifyOnAuthenticationStateChanged()
        {
            var regisPrincipal = CreatePrincipal(SeedData.RegisAccount.Id, RoleKind.Account);

            this.userContextResolverMock
                .Setup(resolver => resolver.ResolveUserAsync(regisPrincipal, It.IsAny<CancellationToken>()))
                .ReturnsAsync((SeedData.RegisAccount, [RoleKind.Account]));

            this.authenticationStateProvider.SetAuthenticationState(regisPrincipal);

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
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, userId.ToString()),
                new(ClaimTypes.Role, role.ToString())
            };

            var identity = new ClaimsIdentity(claims, "AuthenticationTypes.Federation");
            return new ClaimsPrincipal(identity);
        }
    }
}
