// ------------------------------------------------------------------------------------------------
// <copyright file="AccountPermissionServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Tests.AutoGenPermissionService
{
    using ErrorOr;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Dal.AutoGenPermissionService;

    using Npgsql;

    using NUnit.Framework;

    [TestFixture]
    public class AccountPermissionServiceTestFixture
    {
        private AccountPermissionService permissionService;
        private NpgsqlTransaction transaction;
        private Guid userId;
        private Guid otherUserId;
        private UserContext ownerUserContext;
        private UserContext otherUserContext;
        private UserContext adminUserContext;
        private UserContext anonymousUserContext;

        [SetUp]
        public void SetUp()
        {
            this.transaction = null;
            this.permissionService = new AccountPermissionService();
            this.userId = Guid.NewGuid();
            this.otherUserId = Guid.NewGuid();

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
        public async Task VerifyIsAllowedToUpdate()
        {
            var existingAccount = new Account
            {
                Id = this.userId,
                Name = "Alice",
                Email = "alice@example.com",
                Origin = "https://idp.example.com"
            };

            var updatedAccount = new Account
            {
                Id = this.userId,
                Name = "Alice Updated",
                Email = "alice@example.com",
                Origin = "https://idp.example.com"
            };

            var otherAccount = new Account
            {
                Id = this.otherUserId,
                Name = "Bob",
                Email = "bob@example.com",
                Origin = "https://idp.example.com"
            };

            var modifiedOriginAccount = new Account
            {
                Id = this.userId,
                Name = "Alice",
                Email = "alice@example.com",
                Origin = "https://evil.example.com"
            };

            var modifiedOriginOtherAccount = new Account
            {
                Id = this.otherUserId,
                Name = "Bob",
                Email = "bob@example.com",
                Origin = "https://evil.example.com"
            };

            // Case 1: Anonymous user is unauthorized
            var unauthenticatedResult = await this.permissionService.IsAllowedToUpdate(this.anonymousUserContext, existingAccount, updatedAccount, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthenticatedResult.IsError, Is.True);
                Assert.That(unauthenticatedResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
            }

            // Case 2: Owner updating allowed properties is allowed
            var ownerResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingAccount, updatedAccount, this.transaction);
            Assert.That(ownerResult.IsError, Is.False);

            // Case 3: Non-owner is denied
            var nonOwnerResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingAccount, updatedAccount, this.transaction);
            Assert.That(nonOwnerResult.IsError, Is.True);

            // Case 4: Installation administrator updating another account's allowed properties is allowed
            var adminResult = await this.permissionService.IsAllowedToUpdate(this.adminUserContext, otherAccount, updatedAccount, this.transaction);
            Assert.That(adminResult.IsError, Is.False);

            // Case 5: Owner modifying Origin is forbidden
            var ownerModifyOriginResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingAccount, modifiedOriginAccount, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerModifyOriginResult.IsError, Is.True);
                Assert.That(ownerModifyOriginResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(ownerModifyOriginResult.FirstError.Description, Is.EqualTo("Access denied: cannot modify immutable property 'Origin' on account."));
            }

            // Case 6: Installation administrator modifying Origin is forbidden
            var adminModifyOriginResult = await this.permissionService.IsAllowedToUpdate(this.adminUserContext, otherAccount, modifiedOriginOtherAccount, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminModifyOriginResult.IsError, Is.True);
                Assert.That(adminModifyOriginResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(adminModifyOriginResult.FirstError.Description, Is.EqualTo("Access denied: cannot modify immutable property 'Origin' on account."));
            }
        }
    }
}
