// ------------------------------------------------------------------------------------------------
// <copyright file="APIKeyPermissionServiceTestFixture.cs" company="Starion Group S.A.">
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
    public class APIKeyPermissionServiceTestFixture
    {
        private APIKeyPermissionService permissionService;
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
            this.permissionService = new APIKeyPermissionService();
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
        public async Task VerifyIsAllowedToCreate()
        {
            var ownApiKey = new APIKey { Id = Guid.NewGuid(), Owner = this.userId, Name = "Own Token" };
            var otherApiKey = new APIKey { Id = Guid.NewGuid(), Owner = this.otherUserId, Name = "Other Token" };
            var platformOperatorContext = new UserContext { AccountId = this.userId, Username = "operator", CurrentRoles = [RoleKind.PlatformOperator] };
            var nonOwnerAdminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "nonOwnerAdmin", CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator] };

            // Case 1: Anonymous user is unauthorized
            var unauthResult = await this.permissionService.IsAllowedToCreate(this.anonymousUserContext, ownApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthResult.IsError, Is.True);
                Assert.That(unauthResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
            }

            // Case 2: Platform operator without Account role is forbidden
            var operatorResult = await this.permissionService.IsAllowedToCreate(platformOperatorContext, ownApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(operatorResult.IsError, Is.True);
                Assert.That(operatorResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
            }

            // Case 3: Owner is allowed
            var ownerResult = await this.permissionService.IsAllowedToCreate(this.ownerUserContext, ownApiKey, this.transaction);
            Assert.That(ownerResult.IsError, Is.False);

            // Case 4: Non-owner account creating for another owner is forbidden
            var forOtherResult = await this.permissionService.IsAllowedToCreate(this.ownerUserContext, otherApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(forOtherResult.IsError, Is.True);
                Assert.That(forOtherResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
            }

            // Case 5: Non-owner installation administrator creating for another owner is allowed
            var adminForOtherResult = await this.permissionService.IsAllowedToCreate(nonOwnerAdminContext, otherApiKey, this.transaction);
            Assert.That(adminForOtherResult.IsError, Is.False);
        }

        [Test]
        public async Task VerifyIsAllowedToDelete()
        {
            var apiKey = new APIKey
            {
                Id = Guid.NewGuid(),
                Owner = this.userId,
                Name = "CI Token"
            };

            // Case 1: Anonymous user is denied
            var unauthResult = await this.permissionService.IsAllowedToDelete(this.anonymousUserContext, apiKey, this.transaction);
            Assert.That(unauthResult.IsError, Is.True);

            // Case 2: Owner is allowed
            var ownerResult = await this.permissionService.IsAllowedToDelete(this.ownerUserContext, apiKey, this.transaction);
            Assert.That(ownerResult.IsError, Is.False);

            // Case 3: Other user is denied
            var otherResult = await this.permissionService.IsAllowedToDelete(this.otherUserContext, apiKey, this.transaction);
            Assert.That(otherResult.IsError, Is.True);

            // Case 4: Installation administrator is allowed
            var adminResult = await this.permissionService.IsAllowedToDelete(this.adminUserContext, apiKey, this.transaction);
            Assert.That(adminResult.IsError, Is.False);
        }

        [Test]
        public async Task VerifyIsAllowedToRead()
        {
            var apiKey = new APIKey { Id = Guid.NewGuid(), Owner = this.userId, Name = "CI Token" };
            var nonOwnerAdminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "nonOwnerAdmin", CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator] };

            // Case 1: Anonymous user is denied
            var unauthResult = await this.permissionService.IsAllowedToRead(this.anonymousUserContext, apiKey, this.transaction);
            Assert.That(unauthResult.IsError, Is.True);

            // Case 2: Owner is allowed
            var ownerResult = await this.permissionService.IsAllowedToRead(this.ownerUserContext, apiKey, this.transaction);
            Assert.That(ownerResult.IsError, Is.False);

            // Case 3: Other user is denied
            var otherResult = await this.permissionService.IsAllowedToRead(this.otherUserContext, apiKey, this.transaction);
            Assert.That(otherResult.IsError, Is.True);

            // Case 4: Non-owner installation administrator is allowed
            var adminResult = await this.permissionService.IsAllowedToRead(nonOwnerAdminContext, apiKey, this.transaction);
            Assert.That(adminResult.IsError, Is.False);
        }

        [Test]
        public async Task VerifyIsAllowedToUpdate()
        {
            var existingApiKey = new APIKey { Id = Guid.NewGuid(), Owner = this.userId, Name = "CI Token", SecretHash = [1, 2, 3, 4] };
            var updatedApiKey = new APIKey { Id = existingApiKey.Id, Owner = this.userId, Name = "Renamed Token", SecretHash = [1, 2, 3, 4] };
            var reassignedApiKey = new APIKey { Id = existingApiKey.Id, Owner = this.otherUserId, Name = "Reassigned Token", SecretHash = [1, 2, 3, 4] };
            var modifiedSecretHashApiKey = new APIKey { Id = existingApiKey.Id, Owner = this.userId, Name = "CI Token", SecretHash = [5, 6, 7, 8] };
            var nonOwnerAdminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "nonOwnerAdmin", CurrentRoles = [RoleKind.Account, RoleKind.InstallationAdministrator] };

            // Case 1: Anonymous user is unauthorized
            var unauthResult = await this.permissionService.IsAllowedToUpdate(this.anonymousUserContext, existingApiKey, updatedApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unauthResult.IsError, Is.True);
                Assert.That(unauthResult.FirstError.Type, Is.EqualTo(ErrorType.Unauthorized));
            }

            // Case 2: Owner updating allowed properties is allowed
            var ownerResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingApiKey, updatedApiKey, this.transaction);
            Assert.That(ownerResult.IsError, Is.False);

            // Case 3: Owner reassigning Owner is forbidden
            var ownerReassignResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingApiKey, reassignedApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerReassignResult.IsError, Is.True);
                Assert.That(ownerReassignResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(ownerReassignResult.FirstError.Description, Is.EqualTo("Access denied: cannot reassign apikey owner."));
            }

            // Case 4: Other user is denied
            var otherResult = await this.permissionService.IsAllowedToUpdate(this.otherUserContext, existingApiKey, updatedApiKey, this.transaction);
            Assert.That(otherResult.IsError, Is.True);

            // Case 5: Non-owner installation administrator updating allowed properties is allowed
            var adminResult = await this.permissionService.IsAllowedToUpdate(nonOwnerAdminContext, existingApiKey, updatedApiKey, this.transaction);
            Assert.That(adminResult.IsError, Is.False);

            // Case 6: Non-owner installation administrator reassigning Owner is forbidden
            var adminReassignResult = await this.permissionService.IsAllowedToUpdate(nonOwnerAdminContext, existingApiKey, reassignedApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminReassignResult.IsError, Is.True);
                Assert.That(adminReassignResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(adminReassignResult.FirstError.Description, Is.EqualTo("Access denied: cannot reassign apikey owner."));
            }

            // Case 7: Owner modifying SecretHash is forbidden
            var ownerModifySecretHashResult = await this.permissionService.IsAllowedToUpdate(this.ownerUserContext, existingApiKey, modifiedSecretHashApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ownerModifySecretHashResult.IsError, Is.True);
                Assert.That(ownerModifySecretHashResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(ownerModifySecretHashResult.FirstError.Description, Is.EqualTo("Access denied: cannot modify immutable property 'SecretHash' on apikey."));
            }

            // Case 8: Non-owner installation administrator modifying SecretHash is forbidden
            var adminModifySecretHashResult = await this.permissionService.IsAllowedToUpdate(nonOwnerAdminContext, existingApiKey, modifiedSecretHashApiKey, this.transaction);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(adminModifySecretHashResult.IsError, Is.True);
                Assert.That(adminModifySecretHashResult.FirstError.Type, Is.EqualTo(ErrorType.Forbidden));
                Assert.That(adminModifySecretHashResult.FirstError.Description, Is.EqualTo("Access denied: cannot modify immutable property 'SecretHash' on apikey."));
            }
        }
    }
}
