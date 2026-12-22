// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionsTabTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails.Tabs
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.Extensions.DependencyInjection;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs;
    using Mycelium.Forge.ViewModels.Rows;

    [TestFixture]
    public class PackageVersionsTabTestFixture
    {
        private BunitContext context;
        private Organization organization;
        private Package package;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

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
                Owner = this.organization.Id
            };
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyRendering()
        {
            // Case 1: Empty versions list renders nothing
            var emptyTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, []);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            Assert.That(emptyTab.Markup.Trim(), Has.Length.LessThan(5));

            // Case 2: Null versions list renders nothing
            var nullTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, null!);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            Assert.That(nullTab.Markup.Trim(), Has.Length.LessThan(5));

            // Case 3: Populated versions render in semantic version descending order with badges, download link, and release notes action
            var versionWithReleaseNotes = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.3.0",
                Listed = true,
                SizeInBytes = 2048,
                PublicationDate = DateTime.UtcNow.AddDays(-10),
                ReleaseNotes = "Added power budget module"
            };

            var versionUnlistedNoNotes = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.2.0",
                Listed = false,
                SizeInBytes = 1024,
                PublicationDate = DateTime.UtcNow.AddDays(-1),
                ReleaseNotes = "   "
            };

            var populatedTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, [versionUnlistedNoNotes, versionWithReleaseNotes]);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            var dataTable = populatedTab.FindComponent<BbDataTable<PackageVersionRowViewModel>>();
            var tableRows = populatedTab.FindAll("tbody tr");
            var downloadLinks = populatedTab.FindAll("a");
            var viewButtons = populatedTab.FindComponents<BbButton>().Where(x => x.Markup.Contains("View", StringComparison.Ordinal)).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(dataTable.Instance.AriaLabel, Is.EqualTo("Package versions"));
                Assert.That(dataTable.Instance.ShowPagination, Is.False);
                Assert.That(tableRows, Has.Count.EqualTo(2));
                Assert.That(tableRows[0].TextContent, Does.Contain("1.3.0"));
                Assert.That(tableRows[0].TextContent, Does.Contain("Latest"));
                Assert.That(tableRows[0].TextContent, Does.Contain("Validated"));
                Assert.That(tableRows[0].TextContent, Does.Contain("View"));
                Assert.That(tableRows[1].TextContent, Does.Contain("1.2.0"));
                Assert.That(tableRows[1].TextContent, Does.Contain("Unlisted"));
                Assert.That(tableRows[1].TextContent, Does.Contain("\u2014"));
                Assert.That(downloadLinks, Has.Count.EqualTo(1));
                Assert.That(downloadLinks[0].GetAttribute("href"), Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/artifact"));
                Assert.That(viewButtons, Has.Count.EqualTo(1));
            }

            // Case 4: Up to 10 versions disables pagination
            var tenVersions = Enumerable.Range(1, 10).Select(index => new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = $"1.{index}.0",
                Listed = true,
                PublicationDate = DateTime.UtcNow.AddDays(-index)
            }).ToList();

            var tenVersionsTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, tenVersions);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            Assert.That(tenVersionsTab.FindComponent<BbDataTable<PackageVersionRowViewModel>>().Instance.ShowPagination, Is.False);

            // Case 5: More than 10 versions enables pagination
            var elevenVersions = new List<PackageVersion>(tenVersions)
            {
                new()
                {
                    Id = Guid.NewGuid(),
                    Owner = this.package.Id,
                    Version = "1.11.0",
                    Listed = true,
                    PublicationDate = DateTime.UtcNow.AddDays(-11)
                }
            };

            var elevenVersionsTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, elevenVersions);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            Assert.That(elevenVersionsTab.FindComponent<BbDataTable<PackageVersionRowViewModel>>().Instance.ShowPagination, Is.True);
        }

        [Test]
        public void VerifyOpenReleaseNotesDialog()
        {
            // Case 1: Clicking View opens TextDialog with release notes and version title
            var dialogService = this.context.Services.GetRequiredService<DialogService>();
            var dialogProvider = this.context.Render<BbDialogProvider>();

            var version = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.3.0",
                Listed = true,
                SizeInBytes = 2048,
                PublicationDate = DateTime.UtcNow.AddDays(-1),
                ReleaseNotes = "Fixed telemetry drift"
            };

            var versionsTab = this.context.Render<PackageVersionsTab>(parameters =>
            {
                parameters.Add(x => x.Versions, [version]);
                parameters.Add(x => x.Owner, this.organization);
                parameters.Add(x => x.Package, this.package);
            });

            var viewButton = versionsTab.FindComponents<BbButton>().FirstOrDefault(x => x.Markup.Contains("View", StringComparison.Ordinal));
            Assert.That(viewButton, Is.Not.Null);

            _ = versionsTab.InvokeAsync(() => viewButton!.Find("button").ClickAsync());
            dialogProvider.WaitForAssertion(() => Assert.That(dialogService.Dialogs, Has.Count.EqualTo(1)));

            var textDialog = dialogProvider.FindComponent<TextDialog>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(textDialog.Instance.Text, Is.EqualTo("Fixed telemetry drift"));
                Assert.That(textDialog.Instance.AdditionalClasses, Is.EqualTo("text-sm"));
                Assert.That(dialogProvider.Markup, Does.Contain("Release notes \u2014 1.3.0"));
            }
        }
    }
}
