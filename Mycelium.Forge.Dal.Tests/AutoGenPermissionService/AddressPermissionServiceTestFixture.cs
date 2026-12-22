// ------------------------------------------------------------------------------------------------
// <copyright file="AddressPermissionServiceTestFixture.cs" company="Starion Group S.A.">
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
    public class AddressPermissionServiceTestFixture
    {
        private Mock<IScopeService> scopeServiceMock;
        private AddressPermissionService permissionService;
        private NpgsqlTransaction transaction;
        private Guid userId;
        private Guid otherUserId;
        private Guid organizationId;
        private UserContext ownerUserContext;
        private UserContext otherUserContext;
        private UserContext adminUserContext;
        private UserContext anonymousUserContext;

        [SetUp]
        public void SetUp()
        {
            this.transaction = null;
            this.scopeServiceMock = new Mock<IScopeService>();
            this.permissionService = new AddressPermissionService(this.scopeServiceMock.Object);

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
            var personalAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                AddressLine1 = "123 Main St",
                PostalCode = "12345"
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

            var orgAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                AddressLine1 = "456 Corp Ave",
                PostalCode = "67890"
            };

            var unauthResult = await this.permissionService.IsAllowedToCreate(this.anonymousUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthResult.IsError, Is.True);
                Assert.That(unauthResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            var personalOwnerResult = await this.permissionService.IsAllowedToCreate(this.ownerUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(personalOwnerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var personalOtherResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(personalOtherResult.IsError, Is.True);
                Assert.That(personalOtherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToCreate(this.ownerUserContext, orgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, orgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.True);
                Assert.That(orgMemberResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            var missingScopeId = Guid.NewGuid();

            var missingScopeAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = missingScopeId,
                AddressLine1 = "789 Hidden Rd",
                PostalCode = "11111"
            };

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(Error.NotFound(description: "Scope not found."));

            var errorResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, missingScopeAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorResult.IsError, Is.True);
                Assert.That(errorResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();
            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(ImmutableList<IScope>.Empty);

            var emptyResult = await this.permissionService.IsAllowedToCreate(this.otherUserContext, missingScopeAddress, this.transaction);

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
            var address = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                AddressLine1 = "123 Main St"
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

            var orgAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                AddressLine1 = "456 Corp Ave"
            };

            var ownerResult = await this.permissionService.IsAllowedToDelete(this.ownerUserContext, address, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var otherResult = await this.permissionService.IsAllowedToDelete(this.otherUserContext, address, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(otherResult.IsError, Is.True);
                Assert.That(otherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToDelete(this.ownerUserContext, orgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToDelete(this.otherUserContext, orgAddress, this.transaction);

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
            var personalAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                AddressLine1 = "123 Main St"
            };

            var orgAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                AddressLine1 = "456 Corp Ave"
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

            var anonymousResult = await this.permissionService.IsAllowedToRead(this.anonymousUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anonymousResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.anonymousUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var ownerResult = await this.permissionService.IsAllowedToRead(this.ownerUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var nonOwnerResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nonOwnerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.adminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var adminResult = await this.permissionService.IsAllowedToRead(this.adminUserContext, personalAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.adminUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, orgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            var missingScopeId = Guid.NewGuid();

            var missingScopeAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = missingScopeId,
                AddressLine1 = "789 Hidden Rd"
            };

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(Error.NotFound(description: "Scope not found."));

            var errorResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, missingScopeAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorResult.IsError, Is.True);
                Assert.That(errorResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();
            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == missingScopeId))).ReturnsAsync(ImmutableList<IScope>.Empty);

            var emptyResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, missingScopeAddress, this.transaction);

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
            var existingAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                AddressLine1 = "123 Main St"
            };

            var updatedAddress = new Address
            {
                Id = existingAddress.Id,
                Owner = this.userId,
                AddressLine1 = "123 Main St Suite 200"
            };

            var reassignedAddress = new Address
            {
                Id = existingAddress.Id,
                Owner = this.otherUserId,
                AddressLine1 = "123 Main St Suite 200"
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

            var existingOrgAddress = new Address
            {
                Id = Guid.NewGuid(),
                Owner = this.organizationId,
                AddressLine1 = "456 Corp Ave"
            };

            var updatedOrgAddress = new Address
            {
                Id = existingOrgAddress.Id,
                Owner = this.organizationId,
                AddressLine1 = "456 Corp Ave Suite 100"
            };

            var nonOwnerAdminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "nonOwnerAdmin", CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator] };

            var ownerResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingAddress, updatedAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId))).ReturnsAsync(ImmutableList.Create<IScope>(account));

            var otherResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingAddress, updatedAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(otherResult.IsError, Is.True);
                Assert.That(otherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.userId)), Times.Once());
            }

            this.scopeServiceMock.Invocations.Clear();

            var ownerReassignResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingAddress, reassignedAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerReassignResult.IsError, Is.True);
                Assert.That(ownerReassignResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            var adminReassignResult = await this.permissionService.IsAllowedToUpdate(nonOwnerAdminContext, existingAddress, reassignedAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminReassignResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(It.IsAny<IUserContext>(), It.IsAny<NpgsqlTransaction>(), It.IsAny<CancellationToken>(), It.IsAny<Guid[]>()), Times.Never());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgAdminResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingOrgAddress, updatedOrgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgAdminResult.IsError, Is.False);
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.ownerUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }

            this.scopeServiceMock.Setup(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId))).ReturnsAsync(ImmutableList.Create<IScope>(org));

            var orgMemberResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingOrgAddress, updatedOrgAddress, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(orgMemberResult.IsError, Is.True);
                Assert.That(orgMemberResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                this.scopeServiceMock.Verify(x => x.ReadAsync(this.otherUserContext, this.transaction, CancellationToken.None, It.Is<Guid[]>(ids => ids.Length == 1 && ids[0] == this.organizationId)), Times.Once());
            }
        }
    }
}
