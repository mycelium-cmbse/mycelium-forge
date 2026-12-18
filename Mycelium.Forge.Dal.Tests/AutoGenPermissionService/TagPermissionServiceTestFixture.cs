// ------------------------------------------------------------------------------------------------
// <copyright file="TagPermissionServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Tests.AutoGenPermissionService
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Dal.AutoGenPermissionService;

    using NUnit.Framework;

    [TestFixture]
    public class TagPermissionServiceTestFixture
    {
        private TagPermissionService permissionService;
        private UserContext anonymousContext;
        private UserContext accountContext;
        private UserContext adminContext;
        private Tag tag;

        [SetUp]
        public void SetUp()
        {
            this.permissionService = new TagPermissionService();
            this.tag = new Tag { Id = Guid.NewGuid(), Owner = Guid.NewGuid(), Name = "sysml-v2" };

            this.anonymousContext = new UserContext { AccountId = null, Username = string.Empty, CurrentRoles = [RoleKind.Anonymous] };
            this.accountContext = new UserContext { AccountId = Guid.NewGuid(), Username = "user", CurrentRoles = [RoleKind.Account] };
            this.adminContext = new UserContext { AccountId = Guid.NewGuid(), Username = "admin", CurrentRoles = [RoleKind.InstallationAdministrator] };
        }

        [Test]
        public async Task VerifyPermissions()
        {
            var anonCreate = await this.permissionService.IsAllowedToCreate(this.anonymousContext, this.tag, null);
            var accountCreate = await this.permissionService.IsAllowedToCreate(this.accountContext, this.tag, null);
            var adminCreate = await this.permissionService.IsAllowedToCreate(this.adminContext, this.tag, null);

            var anonRead = await this.permissionService.IsAllowedToRead(this.anonymousContext, this.tag, null);
            var accountRead = await this.permissionService.IsAllowedToRead(this.accountContext, this.tag, null);

            var accountUpdate = await this.permissionService.IsAllowedToUpdate(this.accountContext, this.tag, this.tag, null);
            var adminUpdate = await this.permissionService.IsAllowedToUpdate(this.adminContext, this.tag, this.tag, null);

            var accountDelete = await this.permissionService.IsAllowedToDelete(this.accountContext, this.tag, null);
            var adminDelete = await this.permissionService.IsAllowedToDelete(this.adminContext, this.tag, null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(anonCreate.IsError, Is.True);
                Assert.That(accountCreate.IsError, Is.False);
                Assert.That(adminCreate.IsError, Is.False);
                Assert.That(anonRead.IsError, Is.False);
                Assert.That(accountRead.IsError, Is.False);
                Assert.That(accountUpdate.IsError, Is.True);
                Assert.That(adminUpdate.IsError, Is.False);
                Assert.That(accountDelete.IsError, Is.True);
                Assert.That(adminDelete.IsError, Is.False);
            }
        }
    }
}
