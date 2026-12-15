// ------------------------------------------------------------------------------------------------
// <copyright file="AdministrationTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.Administration
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using DynamicData;

    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Web;
    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.Administration;
    using Mycelium.Forge.Components.Pages.Administration.Tabs;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.Admin;
    using Mycelium.Forge.ViewModels.AdminAccounts;
    using Mycelium.Forge.ViewModels.Administration;

    [TestFixture]
    public class AdministrationTestFixture
    {
        private BunitContext context;
        private Mock<IAdminAccountsViewModel> accountsViewModelMock;
        private Mock<ITagsManagerViewModel> tagsManagerViewModelMock;
        private SourceList<Tag> tagsSourceList;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.accountsViewModelMock = new Mock<IAdminAccountsViewModel>();
            this.tagsManagerViewModelMock = new Mock<ITagsManagerViewModel>();
            this.tagsSourceList = new SourceList<Tag>();

            var account = new Account
            {
                Id = Guid.NewGuid(),
                Name = "Alex Rivera",
                ShortName = "alex.rivera",
                Email = "alex.rivera@example.com"
            };

            List<AdminAccountModel> accounts = [new(account, true, "Verified", "@starion (Admin)")];

            this.accountsViewModelMock.Setup(x => x.Accounts).Returns(accounts);
            this.accountsViewModelMock.Setup(x => x.FilteredAccounts).Returns(accounts);

            this.tagsManagerViewModelMock.Setup(x => x.Tags).Returns(this.tagsSourceList);
            this.tagsManagerViewModelMock.Setup(x => x.FilteredTags).Returns([]);
            this.tagsManagerViewModelMock.Setup(x => x.IsLoading).Returns(false);
            this.tagsManagerViewModelMock.Setup(x => x.CanManageTags).Returns(true);
            this.tagsManagerViewModelMock.Setup(x => x.InitializeViewModel()).Returns(Task.CompletedTask);

            this.context.Services.AddSingleton(this.accountsViewModelMock.Object);
            this.context.Services.AddSingleton(this.tagsManagerViewModelMock.Object);
            this.context.Services.GetRequiredService<NavigationManager>().NavigateTo(PageRoutes.Accounts);
        }

        [TearDown]
        public async Task TearDown()
        {
            this.tagsSourceList.Dispose();
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyGetAccountsCountText()
        {
            var administrationPage = this.context.Render<Administration>();

            var singleCount = administrationPage.Instance.GetAccountsCountText();

            this.accountsViewModelMock.Setup(x => x.FilteredAccounts).Returns(
            [
                new AdminAccountModel(new Account { Name = "User 1" }),
                new AdminAccountModel(new Account { Name = "User 2" })
            ]);

            var multipleCount = administrationPage.Instance.GetAccountsCountText();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(singleCount, Is.EqualTo("1 account"));
                Assert.That(multipleCount, Is.EqualTo("2 accounts"));
            }
        }

        [Test]
        public void VerifyOnAccountMenu()
        {
            var account = new AdminAccountModel(new Account { Name = "Alex Rivera" });
            Assert.That(() => Administration.OnAccountMenu(account), Throws.Nothing);
        }

        [Test]
        public void VerifyOnInitialized()
        {
            var administrationPage = this.context.Render<Administration>();
            Assert.That(administrationPage.Instance, Is.Not.Null);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Administration.StatusFilterOptions, Has.Count.EqualTo(3));
                Assert.That(Administration.VerificationFilterOptions, Has.Count.EqualTo(3));
                Assert.That(administrationPage.Instance.IsTagsTab, Is.False);
                Assert.That(administrationPage.Instance.GetPageTitle(), Is.EqualTo("Accounts"));
                this.accountsViewModelMock.Verify(x => x.InitializeViewModel(string.Empty, AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.All), Times.Once);
                this.tagsManagerViewModelMock.Verify(x => x.InitializeViewModel(), Times.Never);
            }
        }

        [Test]
        public void VerifyOnSearchInputChanged()
        {
            var administrationPage = this.context.Render<Administration>();

            administrationPage.Instance.OnSearchInputChanged("alex");
            var query = administrationPage.Instance.SearchQuery;

            administrationPage.Instance.OnSearchInputChanged(null!);
            var nullQuery = administrationPage.Instance.SearchQuery;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(query, Is.EqualTo("alex"));
                Assert.That(nullQuery, Is.EqualTo(string.Empty));
                this.accountsViewModelMock.Verify(x => x.ApplyFilters("alex", AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.All), Times.Once);
                this.accountsViewModelMock.Verify(x => x.ApplyFilters(string.Empty, AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.All), Times.Once);
            }
        }

        [Test]
        public void VerifyOnStatusFilterChanged()
        {
            var administrationPage = this.context.Render<Administration>();

            administrationPage.Instance.OnStatusFilterChanged("Active");
            var status = administrationPage.Instance.SelectedStatusFilter;

            administrationPage.Instance.OnStatusFilterChanged(null!);
            var nullStatus = administrationPage.Instance.SelectedStatusFilter;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo("Active"));
                Assert.That(nullStatus, Is.EqualTo(AdminAccountsViewModel.AllStatusFilter));
                this.accountsViewModelMock.Verify(x => x.ApplyFilters(string.Empty, "Active", VerificationFilterOption.All), Times.Once);
                this.accountsViewModelMock.Verify(x => x.ApplyFilters(string.Empty, AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.All), Times.Once);
            }
        }

        [Test]
        public void VerifyOnTransfer()
        {
            var administrationPage = this.context.Render<Administration>();
            administrationPage.Instance.OnTransfer();
            this.accountsViewModelMock.Verify(x => x.TransferOwnership(), Times.Once);
        }

        [Test]
        public void VerifyOnVerificationFilterChanged()
        {
            var administrationPage = this.context.Render<Administration>();

            administrationPage.Instance.OnVerificationFilterChanged(VerificationFilterOption.Verified);
            var verification = administrationPage.Instance.SelectedVerificationFilter;

            administrationPage.Instance.OnVerificationFilterChanged(VerificationFilterOption.All);
            var allVerification = administrationPage.Instance.SelectedVerificationFilter;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(verification, Is.EqualTo(VerificationFilterOption.Verified));
                Assert.That(allVerification, Is.EqualTo(VerificationFilterOption.All));
                this.accountsViewModelMock.Verify(x => x.ApplyFilters(string.Empty, AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.Verified), Times.Once);
                this.accountsViewModelMock.Verify(x => x.ApplyFilters(string.Empty, AdminAccountsViewModel.AllStatusFilter, VerificationFilterOption.All), Times.Once);
            }
        }

        [Test]
        public async Task VerifyTagsTabNavigationAndAccessControl()
        {
            // Case 1: Clicking Tags tab navigates to /admin/tags and renders TagsManager when authorized
            var administrationPage = this.context.Render<Administration>();
            var navigationManager = this.context.Services.GetRequiredService<NavigationManager>();

            await administrationPage.Find("#admin-tab-tags").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(navigationManager.Uri, Does.EndWith(PageRoutes.AdminTags));
                Assert.That(administrationPage.Instance.IsTagsTab, Is.True);
                Assert.That(administrationPage.Instance.GetPageTitle(), Is.EqualTo("Tags"));
                Assert.That(administrationPage.FindComponents<TagsManager>(), Has.Count.EqualTo(1));
                this.tagsManagerViewModelMock.Verify(x => x.InitializeViewModel(), Times.Once);
            }

            // Case 2: External route navigation is ignored by SyncActiveTab
            navigationManager.NavigateTo("/packages");
            Assert.That(administrationPage.Instance.IsTagsTab, Is.True);

            // Case 3: Switching back to Accounts tab navigates to /admin/accounts and returning to Tags does not re-initialize
            await administrationPage.Find("#admin-tab-accounts").ClickAsync(new MouseEventArgs());

            using (Assert.EnterMultipleScope())
            {
                Assert.That(navigationManager.Uri, Does.EndWith(PageRoutes.Accounts));
                Assert.That(administrationPage.Instance.IsTagsTab, Is.False);
            }

            await administrationPage.Find("#admin-tab-tags").ClickAsync(new MouseEventArgs());
            this.tagsManagerViewModelMock.Verify(x => x.InitializeViewModel(), Times.Once);

            // Case 4: Unauthorized user on Tags tab renders TagsManager with access denied empty state
            this.tagsManagerViewModelMock.Setup(x => x.CanManageTags).Returns(false);
            navigationManager.NavigateTo(PageRoutes.AdminTags);
            var deniedPage = this.context.Render<Administration>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(deniedPage.Instance.IsTagsTab, Is.True);
                Assert.That(deniedPage.FindComponents<TagsManager>(), Has.Count.EqualTo(1));
                Assert.That(deniedPage.Markup, Does.Contain("Access denied"));
            }
        }

        [Test]
        public void VerifyRenderingWithEmptyAndNonActiveAccounts()
        {
            this.accountsViewModelMock.Setup(x => x.FilteredAccounts).Returns([]);
            var emptyPage = this.context.Render<Administration>();

            var pendingAccount = new AdminAccountModel(new Account { Name = "Pending User", ShortName = "pending.user", Email = "pending@example.com" }, false, "Pending", "None", ScopeStatusKind.DEACTIVATED);

            this.accountsViewModelMock.Setup(x => x.FilteredAccounts).Returns([pendingAccount]);
            var pendingPage = this.context.Render<Administration>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyPage.Markup, Does.Contain("No accounts match the current filter."));
                Assert.That(pendingPage.Markup, Does.Contain("Pending"));
                Assert.That(pendingPage.Markup, Does.Contain("DEACTIVATED"));
                Assert.That(pendingPage.FindAll($"a[href='{PageRoutes.GetAccountRoute("pending.user")}']"), Has.Count.GreaterThan(0));
            }
        }
    }
}
