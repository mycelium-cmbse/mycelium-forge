// ------------------------------------------------------------------------------------------------
// <copyright file="PackageDetailsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.AspNetCore.Components;
    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.PackageDetails;
    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs;
    using Mycelium.Forge.Services;
    using Mycelium.Forge.Tests.TestHelpers;
    using Mycelium.Forge.ViewModels.PackageDetails;

    [TestFixture]
    public class PackageDetailsTestFixture
    {
        private BunitContext context;
        private Mock<IPackageDetailsViewModel> viewModelMock;
        private Mock<IPackageDetailsActionsViewModel> actionsViewModelMock;
        private Package package;
        private Organization organization;
        private PackageVersion packageVersion;
        private PackageType packageType;
        private License apacheLicense;
        private License mitLicense;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.viewModelMock = new Mock<IPackageDetailsViewModel>();
            this.actionsViewModelMock = new Mock<IPackageDetailsActionsViewModel>();

            this.organization = new Organization
            {
                Id = Guid.NewGuid(),
                Name = "Starion Group",
                ShortName = "starion"
            };

            this.package = new Package
            {
                Id = Guid.NewGuid(),
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr",
                Description = "Power subsystem metamodel",
                Owner = this.organization.Id,
                CreatedAt = DateTime.UtcNow.AddDays(-30)
            };

            this.packageVersion = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.3.0",
                PublicationDate = DateTime.UtcNow.AddDays(-5),
                Listed = true
            };

            this.packageType = new PackageType
            {
                Id = Guid.NewGuid(),
                Name = "SysML v2"
            };

            this.apacheLicense = new License
            {
                Id = Guid.NewGuid(),
                Name = "Apache License 2.0",
                SpdxIdentifier = "Apache-2.0",
                LicenseText = "Apache License 2.0 text"
            };

            this.mitLicense = new License
            {
                Id = Guid.NewGuid(),
                Name = "MIT License",
                SpdxIdentifier = "MIT",
                LicenseText = "MIT License text"
            };

            this.viewModelMock.SetupGet(x => x.Package).Returns(this.package);
            this.viewModelMock.SetupGet(x => x.Owner).Returns(this.organization);
            this.viewModelMock.SetupGet(x => x.PackageType).Returns(this.packageType);
            this.viewModelMock.SetupGet(x => x.CurrentVersion).Returns(this.packageVersion);
            this.viewModelMock.SetupGet(x => x.Versions).Returns([this.packageVersion]);
            this.viewModelMock.SetupGet(x => x.ApplicableLicenses).Returns([this.apacheLicense]);
            this.viewModelMock.SetupGet(x => x.Tags).Returns([]);
            this.viewModelMock.SetupGet(x => x.Maintainers).Returns([]);
            this.viewModelMock.SetupGet(x => x.Dependencies).Returns([]);
            this.viewModelMock.SetupGet(x => x.Dependents).Returns([]);

            this.viewModelMock.SetupGet(x => x.QualityChecks).Returns(
            [
                ("Schema check", "Passed", true),
                ("Dependency check", "Passed", true)
            ]);

            this.SetupAccessFlags(true, false);

            this.context.Services.AddSingleton(this.viewModelMock.Object);
            this.context.Services.AddSingleton(this.actionsViewModelMock.Object);
            this.context.Services.AddSingleton(new Mock<IJsInterop>().Object);

            var contentsTabViewModelMock = new Mock<IPackageContentsTabViewModel>();
            contentsTabViewModelMock.SetupGet(x => x.TreeNodes).Returns([]);
            contentsTabViewModelMock.SetupGet(x => x.ErrorMessage).Returns(string.Empty);
            contentsTabViewModelMock.Setup(x => x.InitializeAsync(It.IsAny<IPackage>(), It.IsAny<IScope>(), It.IsAny<IPackageVersion>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            this.context.Services.AddSingleton(contentsTabViewModelMock.Object);

            var contentsTreeViewModelMock = new Mock<IPackageContentsTreeViewModel>();
            contentsTreeViewModelMock.SetupGet(x => x.TreeNodes).Returns([]);
            contentsTreeViewModelMock.SetupGet(x => x.ExpandedValues).Returns(new HashSet<string>(StringComparer.Ordinal));
            contentsTreeViewModelMock.SetupGet(x => x.SearchText).Returns(string.Empty);
            contentsTreeViewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([]);
            this.context.Services.AddSingleton(contentsTreeViewModelMock.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyGetContentTabClass()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();

            packageDetailsPage.Instance.SelectedContentTab = PackageTabConstants.Overview;
            var activeClass = packageDetailsPage.Instance.GetContentTabClass(PackageTabConstants.Overview);
            var inactiveClass = packageDetailsPage.Instance.GetContentTabClass(PackageTabConstants.Contents);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(activeClass, Does.Contain("bg-primary/10"));
                Assert.That(activeClass, Does.Contain("text-primary font-semibold"));
                Assert.That(inactiveClass, Does.Contain("text-muted-foreground"));
            }
        }

        [Test]
        public void VerifyGetLicenseHref()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var licenseHref = packageDetailsPage.Instance.GetLicenseHref(this.apacheLicense);

            Assert.That(licenseHref, Is.EqualTo(PageRoutes.GetPackageRoute("starion", "ecss-mm-pwr", PackageTabConstants.Licenses, "Apache-2.0")));
        }

        [Test]
        public void VerifyGetLicenseSummary()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var singleLicenseSummary = packageDetailsPage.Instance.GetLicenseSummary();

            this.viewModelMock.SetupGet(x => x.ApplicableLicenses).Returns([this.apacheLicense, this.mitLicense]);
            var multipleLicensesSummary = packageDetailsPage.Instance.GetLicenseSummary();

            this.viewModelMock.SetupGet(x => x.ApplicableLicenses).Returns([]);
            var emptyLicenseSummary = packageDetailsPage.Instance.GetLicenseSummary();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(singleLicenseSummary, Is.EqualTo("Apache-2.0"));
                Assert.That(multipleLicensesSummary, Is.EqualTo("Apache-2.0, MIT"));
                Assert.That(emptyLicenseSummary, Is.EqualTo("No license"));
            }
        }

        [Test]
        public void VerifyGetPackageUrl()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var purl = packageDetailsPage.Instance.GetPackageUrl();

            Assert.That(purl, Is.EqualTo("pkg:forge/starion/ecss-mm-pwr@1.3.0"));
        }

        [Test]
        public void VerifyGetPublishedAgo()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var publishedAgo = packageDetailsPage.Instance.GetPublishedAgo();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(publishedAgo, Is.Not.Null);
                Assert.That(publishedAgo, Is.Not.Empty);
            }
        }

        [Test]
        public void VerifyGetQualityScore()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var score = packageDetailsPage.Instance.GetQualityScore();

            this.viewModelMock.SetupGet(x => x.QualityChecks).Returns([]);
            var emptyScore = packageDetailsPage.Instance.GetQualityScore();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(score, Is.EqualTo("2/2 checks"));
                Assert.That(emptyScore, Is.Empty);
            }
        }

        [Test]
        public void VerifyGetReleaseStatus()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>();
            var status = packageDetailsPage.Instance.GetReleaseStatus();

            this.packageVersion.Listed = false;
            var deprecatedStatus = packageDetailsPage.Instance.GetReleaseStatus();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(status, Is.EqualTo("Latest stable"));
                Assert.That(deprecatedStatus, Is.EqualTo("Deprecated"));
            }
        }

        [Test]
        public void VerifyOnInitializedAsync()
        {
            var packageDetailsPage = this.context.Render<PackageDetails>(parameters =>
            {
                parameters.Add(p => p.Scope, "starion");
                parameters.Add(p => p.PackageShortname, "ecss-mm-pwr");
                parameters.Add(p => p.Tab, PackageTabConstants.Contents);
            });

            var defaultPackageDetailsPage = this.context.Render<PackageDetails>(parameters =>
            {
                parameters.Add(p => p.Scope, "starion");
                parameters.Add(p => p.PackageShortname, "ecss-mm-pwr");
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(packageDetailsPage.Instance.SelectedContentTab, Is.EqualTo(PackageTabConstants.Contents));
                this.viewModelMock.Verify(x => x.InitializeViewModel("ecss-mm-pwr", "starion", PackageTabConstants.Contents), Times.Once);
                Assert.That(defaultPackageDetailsPage.Instance.SelectedContentTab, Is.EqualTo(PackageTabConstants.Overview));
                this.viewModelMock.Verify(x => x.InitializeViewModel("ecss-mm-pwr", "starion", PackageTabConstants.Overview), Times.Once);
            }
        }

        [Test]
        public void VerifyRendering()
        {
            this.viewModelMock.SetupGet(x => x.Package).Returns((IPackage)null!);
            var nullPackageDetailsPage = this.context.Render<PackageDetails>();
            Assert.That(nullPackageDetailsPage.Markup.Trim(), Has.Length.LessThan(5));

            this.viewModelMock.SetupGet(x => x.Package).Returns(this.package);
            var maintainer = new Account { Id = Guid.NewGuid(), Name = "R. Andre", ShortName = "r-andre" };
            this.viewModelMock.SetupGet(x => x.Maintainers).Returns([maintainer]);
            this.SetupAccessFlags(true, false);
            var activePackageDetailsPage = this.context.Render<PackageDetails>();
            var activeSettingsButton = activePackageDetailsPage.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("package-details-settings-button"));

            this.viewModelMock.SetupGet(x => x.Owner).Returns(maintainer);
            var accountOwnerComponent = this.context.Render<PackageDetails>();
            this.viewModelMock.SetupGet(x => x.Owner).Returns(this.organization);

            var maintainerLinks = activePackageDetailsPage.FindAll($"a[href='{PageRoutes.GetAccountRoute("r-andre")}']");
            var licenseLinks = activePackageDetailsPage.FindAll($"a[href='{PageRoutes.GetPackageRoute("starion", "ecss-mm-pwr", PackageTabConstants.Licenses)}']");
            var licenseBadgeLinks = activePackageDetailsPage.FindAll($"a[href='{PageRoutes.GetPackageRoute("starion", "ecss-mm-pwr", PackageTabConstants.Licenses, "Apache-2.0")}']");

            this.viewModelMock.SetupGet(x => x.ApplicableLicenses).Returns([]);

            var noLicenseDetailsPage = this.context.Render<PackageDetails>(parameters =>
            {
                parameters.Add(p => p.Scope, "starion");
                parameters.Add(p => p.PackageShortname, "ecss-mm-pwr");
                parameters.Add(p => p.Tab, PackageTabConstants.Licenses);
            });

            this.viewModelMock.SetupGet(x => x.ApplicableLicenses).Returns([this.apacheLicense]);

            var licensesTab = noLicenseDetailsPage.FindComponents<PackageLicensesTab>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("ECSS-MM-PWR"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("Power subsystem metamodel"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("Apache-2.0"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("DOWNLOADS"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("QUALITY"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("LATEST"));
                Assert.That(activePackageDetailsPage.Markup, Does.Contain("PUBLISHED"));
                Assert.That(licenseLinks, Has.Count.EqualTo(1));
                Assert.That(licenseBadgeLinks, Has.Count.EqualTo(1));
                Assert.That(noLicenseDetailsPage.Markup, Does.Contain("No license"));
                Assert.That(noLicenseDetailsPage.Markup, Does.Contain("None"));
                Assert.That(licensesTab, Has.Count.EqualTo(1));
                Assert.That(activePackageDetailsPage.FindAll($"a[href='{PageRoutes.GetOrganizationRoute("starion")}']"), Has.Count.GreaterThan(0));
                Assert.That(maintainerLinks, Has.Count.EqualTo(1));
                Assert.That(maintainerLinks[0].TextContent.Trim(), Is.EqualTo("R. Andre"));
                Assert.That(accountOwnerComponent.FindAll($"a[href='{PageRoutes.GetAccountRoute("r-andre")}']"), Has.Count.GreaterThan(0));
                Assert.That(activeSettingsButton, Is.Not.Null);
            }

            // Case: Versions tab receives concrete PackageVersion list
            var versionsDetailsPage = this.context.Render<PackageDetails>(parameters =>
            {
                parameters.Add(p => p.Scope, "starion");
                parameters.Add(p => p.PackageShortname, "ecss-mm-pwr");
                parameters.Add(p => p.Tab, PackageTabConstants.Versions);
            });

            var versionsTab = versionsDetailsPage.FindComponents<PackageVersionsTab>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(versionsTab, Has.Count.EqualTo(1));
                Assert.That(versionsTab[0].Instance.Versions, Has.Count.EqualTo(1));
                Assert.That(versionsTab[0].Instance.Versions[0], Is.EqualTo(this.packageVersion));
            }

            this.SetupAccessFlags(false, true);
            var maintainerPackageDetailsPage = this.context.Render<PackageDetails>();
            var maintainerSettingsButton = maintainerPackageDetailsPage.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("package-details-settings-button"));
            var maintainerMigrateButton = maintainerPackageDetailsPage.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("package-details-migrate-in-bloom-button"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(maintainerSettingsButton, Is.Not.Null);
                Assert.That(maintainerMigrateButton, Is.Null);
            }

            this.SetupAccessFlags(false, false, true);
            var teamManagerDetailsPage = this.context.Render<PackageDetails>();
            var teamManagerSettingsButton = teamManagerDetailsPage.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("package-details-settings-button"));
            Assert.That(teamManagerSettingsButton, Is.Not.Null);

            this.SetupAccessFlags(false, false);
            var readerPackageDetailsPage = this.context.Render<PackageDetails>();
            var readerSettingsButton = readerPackageDetailsPage.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("package-details-settings-button"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(readerSettingsButton, Is.Null);
                Assert.That(readerPackageDetailsPage.Markup, Does.Not.Contain("Homepage"));
                Assert.That(readerPackageDetailsPage.Markup, Does.Not.Contain("Documentation"));
                Assert.That(readerPackageDetailsPage.Markup, Does.Not.Contain("Repository"));
            }

            this.package.HomepageUrl = "https://example.com/";
            this.package.DocumentationUrl = "http://docs.example.com/guide/";
            this.package.RepositoryUrl = "https://github.com/org/repo";
            var urlsPackageDetailsPage = this.context.Render<PackageDetails>();

            var homepageLinks = urlsPackageDetailsPage.FindAll("a[href='https://example.com/']");
            var documentationLinks = urlsPackageDetailsPage.FindAll("a[href='http://docs.example.com/guide/']");
            var repositoryLinks = urlsPackageDetailsPage.FindAll("a[href='https://github.com/org/repo']");
            var packageUrlSpans = urlsPackageDetailsPage.FindAll("span[title='pkg:forge/starion/ecss-mm-pwr@1.3.0']");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(packageUrlSpans, Has.Count.EqualTo(1));
                Assert.That(homepageLinks, Has.Count.EqualTo(1));
                Assert.That(homepageLinks[0].GetAttribute("title"), Is.EqualTo("https://example.com/"));
                Assert.That(homepageLinks[0].GetAttribute("target"), Is.EqualTo("_blank"));
                Assert.That(homepageLinks[0].GetAttribute("rel"), Is.EqualTo("noopener noreferrer"));
                Assert.That(homepageLinks[0].TextContent.Trim(), Is.EqualTo("example.com"));
                Assert.That(documentationLinks, Has.Count.EqualTo(1));
                Assert.That(documentationLinks[0].GetAttribute("title"), Is.EqualTo("http://docs.example.com/guide/"));
                Assert.That(documentationLinks[0].TextContent.Trim(), Is.EqualTo("docs.example.com/guide"));
                Assert.That(repositoryLinks, Has.Count.EqualTo(1));
                Assert.That(repositoryLinks[0].GetAttribute("title"), Is.EqualTo("https://github.com/org/repo"));
                Assert.That(repositoryLinks[0].TextContent.Trim(), Is.EqualTo("github.com/org/repo"));
            }

            this.package.HomepageUrl = "   ";
            this.package.DocumentationUrl = string.Empty;
            this.package.RepositoryUrl = null;
            var emptyUrlsPackageDetailsPage = this.context.Render<PackageDetails>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyUrlsPackageDetailsPage.Markup, Does.Not.Contain("Homepage"));
                Assert.That(emptyUrlsPackageDetailsPage.Markup, Does.Not.Contain("Documentation"));
                Assert.That(emptyUrlsPackageDetailsPage.Markup, Does.Not.Contain("Repository"));
            }
        }

        [Test]
        public void VerifySelectContentTab()
        {
            var navigationManager = this.context.Services.GetRequiredService<NavigationManager>();

            var packageDetailsPage = this.context.Render<PackageDetails>(parameters =>
            {
                parameters.Add(p => p.Scope, "starion");
                parameters.Add(p => p.PackageShortname, "ecss-mm-pwr");
            });

            packageDetailsPage.Instance.SelectContentTab(PackageTabConstants.Dependencies);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(packageDetailsPage.Instance.SelectedContentTab, Is.EqualTo(PackageTabConstants.Dependencies));
                Assert.That(navigationManager.Uri, Does.Contain("/packages/starion/ecss-mm-pwr/dependencies"));
            }
        }

        private void SetupAccessFlags(bool isUserAdmin, bool canManageVersions, bool canManagePackageTeam = false)
        {
            this.viewModelMock.SetupGet(x => x.IsUserAdmin).Returns(isUserAdmin);
            this.viewModelMock.SetupGet(x => x.CanManageVersions).Returns(canManageVersions);
            this.viewModelMock.SetupGet(x => x.CanManagePackageTeam).Returns(canManagePackageTeam);
        }
    }
}
