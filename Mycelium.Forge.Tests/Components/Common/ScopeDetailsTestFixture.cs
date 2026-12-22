// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeDetailsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Common
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.ViewModels.Rows;

    [TestFixture]
    public class ScopeDetailsTestFixture
    {
        private BunitContext context;
        private Organization organization;
        private Account accountWithWebsite;
        private Account accountWithoutSubtitle;
        private IReadOnlyList<PackageRowViewModel> packages;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            var organizationId = Guid.NewGuid();
            var packageId = Guid.NewGuid();
            var packageTypeId = Guid.NewGuid();

            this.organization = new Organization
            {
                Id = organizationId,
                Name = "Starion Group",
                ShortName = "starion",
                Origin = "Systems engineering",
                CreatedAt = new DateTime(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            this.accountWithWebsite = new Account
            {
                Id = Guid.NewGuid(),
                Name = "R. Andre",
                ShortName = "r-andre",
                Origin = "local",
                Website = "https://stariongroup.eu",
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            this.accountWithoutSubtitle = new Account
            {
                Id = Guid.NewGuid(),
                Name = "S. Kramer",
                ShortName = "s-kramer",
                Origin = "local",
                CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var package = new Package
            {
                Id = packageId,
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr",
                Owner = organizationId,
                PackageType = packageTypeId
            };

            var packageType = new PackageType
            {
                Id = packageTypeId,
                Name = "SysML v2"
            };

            this.packages = PackageRowViewModel.GenerateRows([package], [this.organization, packageType]);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyRendering()
        {
            // Null scope renders nothing
            var nullScopeComponent = this.context.Render<ScopeDetails>();
            Assert.That(nullScopeComponent.Markup.Trim(), Has.Length.LessThan(5));

            // Organization with address, packages, and settings button (Origin must NOT be displayed)
            var organizationComponent = this.context.Render<ScopeDetails>(parameters => parameters.Add(p => p.Scope, this.organization).Add(p => p.Packages, this.packages).Add(p => p.Address, "Noordwijk, Netherlands").Add(p => p.ShowSettingsButton, true));
            var orgSettingsButton = organizationComponent.Find("#scope-details-settings-button");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(organizationComponent.Markup, Does.Contain("Starion Group"));
                Assert.That(organizationComponent.Markup, Does.Contain("@starion"));
                Assert.That(organizationComponent.Markup, Does.Contain("Noordwijk, Netherlands"));
                Assert.That(organizationComponent.Markup, Does.Not.Contain("Systems engineering"));
                Assert.That(organizationComponent.FindAll("#scope-details-website"), Has.Count.EqualTo(0));
                Assert.That(organizationComponent.Markup, Does.Contain("1 package · member since 2023"));
                Assert.That(organizationComponent.Markup, Does.Contain("ECSS-MM-PWR"));
                Assert.That(orgSettingsButton.GetAttribute("href"), Is.EqualTo(PageRoutes.GetOrganizationSettingsRoute("starion")));
            }

            // Account with both address and website, no packages, and settings button
            var accountWithBothComponent = this.context.Render<ScopeDetails>(parameters => parameters.Add(p => p.Scope, this.accountWithWebsite).Add(p => p.Packages, []).Add(p => p.Address, "Toulouse, France").Add(p => p.ShowSettingsButton, true));
            var bothWebsite = accountWithBothComponent.Find("#scope-details-website");
            var accountSettingsButton = accountWithBothComponent.Find("#scope-details-settings-button");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accountWithBothComponent.Markup, Does.Contain("R. Andre"));
                Assert.That(accountWithBothComponent.Markup, Does.Contain("@r-andre"));
                Assert.That(accountWithBothComponent.Markup, Does.Contain("Toulouse, France"));
                Assert.That(bothWebsite.TextContent.Trim(), Is.EqualTo("https://stariongroup.eu"));
                Assert.That(bothWebsite.GetAttribute("href"), Is.EqualTo("https://stariongroup.eu"));
                Assert.That(accountWithBothComponent.Markup, Does.Contain("0 packages · member since 2024"));
                Assert.That(accountWithBothComponent.Markup, Does.Contain("No packages found"));
                Assert.That(accountSettingsButton.GetAttribute("href"), Is.EqualTo(PageRoutes.AccountSettings));
            }

            // Account with website only (no address)
            var accountWithWebsiteOnlyComponent = this.context.Render<ScopeDetails>(parameters => parameters.Add(p => p.Scope, this.accountWithWebsite).Add(p => p.Packages, []).Add(p => p.ShowSettingsButton, true));
            var websiteOnly = accountWithWebsiteOnlyComponent.Find("#scope-details-website");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accountWithWebsiteOnlyComponent.FindAll("#scope-details-address"), Has.Count.EqualTo(0));
                Assert.That(websiteOnly.GetAttribute("href"), Is.EqualTo("https://stariongroup.eu"));
            }

            // Account with neither address nor website, settings button hidden
            var accountWithoutDetailsComponent = this.context.Render<ScopeDetails>(parameters => parameters.Add(p => p.Scope, this.accountWithoutSubtitle).Add(p => p.Packages, []).Add(p => p.ShowSettingsButton, false));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(accountWithoutDetailsComponent.Markup, Does.Not.Contain("local"));
                Assert.That(accountWithoutDetailsComponent.FindAll("#scope-details-address"), Has.Count.EqualTo(0));
                Assert.That(accountWithoutDetailsComponent.FindAll("#scope-details-website"), Has.Count.EqualTo(0));
                Assert.That(accountWithoutDetailsComponent.FindAll("#scope-details-settings-button"), Has.Count.EqualTo(0));
            }
        }
    }
}
