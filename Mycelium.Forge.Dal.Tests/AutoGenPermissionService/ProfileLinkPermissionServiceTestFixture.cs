// ------------------------------------------------------------------------------------------------
// <copyright file="ProfileLinkPermissionServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Tests.AutoGenPermissionService
{
    using System.Collections.Immutable;

    using ErrorOr;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Dal.AutoGenPermissionService;
    using Mycelium.Forge.Dal.Services;

    using Npgsql;

    using NUnit.Framework;

    [TestFixture]
    public class ProfileLinkPermissionServiceTestFixture
    {
        private Mock<IScopeService> scopeServiceMock;
        private ProfileLinkPermissionService permissionService;
        private NpgsqlTransaction transaction;
        private Guid userId;
        private Guid otherUserId;
        private Guid organizationId;
        private UserContext ownerUserContext;
        private UserContext otherUserContext;
        private UserContext orgAdminUserContext;
        private UserContext adminUserContext;
        private UserContext anonymousUserContext;

        [SetUp]
        public void SetUp()
        {
            this.transaction = null;
            this.scopeServiceMock = new Mock<IScopeService>();
            this.permissionService = new ProfileLinkPermissionService(this.scopeServiceMock.Object);

            this.userId = Guid.NewGuid();
            this.otherUserId = Guid.NewGuid();
            this.organizationId = Guid.NewGuid();

            this.ownerUserContext = new UserContext
            {
                AccountId = this.userId,
                Username = "ownerUser",
                CurrentRoles = [RoleKind.Account]
            };

            this.otherUserContext = new UserContext
            {
                AccountId = this.otherUserId,
                Username = "otherUser",
                CurrentRoles = [RoleKind.Account]
            };

            this.orgAdminUserContext = new UserContext
            {
                AccountId = this.userId,
                Username = "orgAdminUser",
                CurrentRoles = [RoleKind.Account]
            };

            this.adminUserContext = new UserContext
            {
                AccountId = this.userId,
                Username = "adminUser",
                CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator]
            };

            this.anonymousUserContext = new UserContext
            {
                AccountId = null,
                Username = string.Empty,
                CurrentRoles = [RoleKind.Anonymous]
            };
        }

        [Test]
        public async Task VerifyIsAllowedToCreate()
        {
            var personalLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                Uri = "https://github.com/alice"
            };

            var account = new Account
            {
                Id = this.userId
            };

            var org = new Organization
            {
                Id = this.organizationId,
                Administrator = [this.userId],
                Member = [this.userId, this.otherUserId]
            };

            var orgLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                Uri = "https://github.com/my-org"
            };

            var unauthResult = await this.permissionService.IsAllowedToCreate(this.anonymousUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthResult.IsError, Is.True);
                Assert.That(unauthResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            var personalOwnerResult = await this.permissionService.IsAllowedToCreate(this.ownerUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(personalOwnerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var personalOtherResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(personalOtherResult.IsError, Is.True);
                Assert.That(personalOtherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToCreate(this.orgAdminUserContext, orgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, orgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.True);
                Assert.That(orgMemberResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            var missingScopeId = Guid.NewGuid();

            var missingScopeLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = missingScopeId,
                Uri = "https://github.com/hidden"
            };

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(Error.NotFound(description: "Scope not found."));

            var errorResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, missingScopeLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorResult.IsError, Is.True);
                Assert.That(errorResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();
            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(ImmutableList<IScope>.Empty);

            var emptyResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, missingScopeLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyResult.IsError, Is.True);
                Assert.That(emptyResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }
        }

        [Test]
        public async Task VerifyIsAllowedToDelete()
        {
            var link = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                Uri = "https://github.com/alice"
            };

            var account = new Account
            {
                Id = this.userId
            };

            var org = new Organization
            {
                Id = this.organizationId,
                Administrator = [this.userId],
                Member = [this.userId, this.otherUserId]
            };

            var orgLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                Uri = "https://github.com/my-org"
            };

            var ownerResult = await this.permissionService.IsAllowedToDelete(this.ownerUserContext, link, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var otherResult = await this.permissionService.IsAllowedToDelete(this.otherUserContext, link, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(otherResult.IsError, Is.True);
                Assert.That(otherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToDelete(this.orgAdminUserContext, orgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToDelete(this.otherUserContext, orgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.True);
                Assert.That(orgMemberResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }
        }

        [Test]
        public async Task VerifyIsAllowedToRead()
        {
            var personalLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                Uri = "https://github.com/alice"
            };

            var orgLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                Uri = "https://github.com/my-org"
            };

            var account = new Account
            {
                Id = this.userId
            };

            var org = new Organization
            {
                Id = this.organizationId,
                Administrator = [this.userId],
                Member = [this.userId, this.otherUserId]
            };

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.anonymousUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var anonymousResult = await this.permissionService.IsAllowedToRead(this.anonymousUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anonymousResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.anonymousUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var ownerResult = await this.permissionService.IsAllowedToRead(this.ownerUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var otherResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(otherResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.adminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var adminResult = await this.permissionService.IsAllowedToRead(this.adminUserContext, personalLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.adminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, orgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            var missingScopeId = Guid.NewGuid();

            var missingScopeLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = missingScopeId,
                Uri = "https://github.com/hidden"
            };

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(Error.NotFound(description: "Scope not found."));

            var errorResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, missingScopeLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorResult.IsError, Is.True);
                Assert.That(errorResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();
            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(ImmutableList<IScope>.Empty);

            var emptyResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, missingScopeLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyResult.IsError, Is.True);
                Assert.That(emptyResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }
        }

        [Test]
        public async Task VerifyIsAllowedToUpdate()
        {
            var existingLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                Uri = "https://github.com/alice"
            };

            var updatedLink = new ProfileLink
            {
                Id = existingLink.Id,
                Owner = this.userId,
                Uri = "https://github.com/alice-updated"
            };

            var reassignedLink = new ProfileLink
            {
                Id = existingLink.Id,
                Owner = this.otherUserId,
                Uri = "https://github.com/alice-updated"
            };

            var account = new Account
            {
                Id = this.userId
            };

            var org = new Organization
            {
                Id = this.organizationId,
                Administrator = [this.userId],
                Member = [this.userId, this.otherUserId]
            };

            var existingOrgLink = new ProfileLink
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                Uri = "https://github.com/my-org"
            };

            var updatedOrgLink = new ProfileLink
            {
                Id = existingOrgLink.Id,
                Owner = this.organizationId,
                Uri = "https://github.com/my-org-updated"
            };

            var nonOwnerAdminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "nonOwnerAdmin", CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator] };

            var ownerResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingLink, updatedLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var otherResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingLink, updatedLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(otherResult.IsError, Is.True);
                Assert.That(otherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();

            var ownerReassignResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingLink, reassignedLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerReassignResult.IsError, Is.True);
                Assert.That(ownerReassignResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            var adminReassignResult = await this.permissionService.IsAllowedToUpdate(nonOwnerAdminContext, existingLink, reassignedLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminReassignResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToUpdate(this.orgAdminUserContext, existingOrgLink, updatedOrgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.orgAdminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingOrgLink, updatedOrgLink, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.True);
                Assert.That(orgMemberResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }
        }
    }
}
