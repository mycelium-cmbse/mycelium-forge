// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTabTestFixture.cs" company="Starion Group S.A.">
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
    using System.Threading;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.ViewModels.PackageDetails;

    [TestFixture]
    public class PackageContentsTabTestFixture
    {
        private BunitContext context;
        private Mock<IPackageContentsTabViewModel> viewModelMock;
        private Mock<IPackageContentsTreeViewModel> treeViewModelMock;
        private Package package;
        private Organization owner;
        private PackageVersion packageVersion;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.viewModelMock = new Mock<IPackageContentsTabViewModel>();
            this.treeViewModelMock = new Mock<IPackageContentsTreeViewModel>();

            this.owner = new Organization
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
                Owner = this.owner.Id
            };

            this.packageVersion = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = this.package.Id,
                Version = "1.3.0",
                FileExtension = "zip",
                SizeInBytes = 2048,
                CheckSum = "abcdef1234567890abcdef1234567890"
            };

            this.viewModelMock.SetupGet(x => x.TreeNodes).Returns([]);
            this.viewModelMock.SetupGet(x => x.ErrorMessage).Returns(string.Empty);
            this.viewModelMock.SetupGet(x => x.MaximumPreviewSize).Returns(50 * 1024 * 1024);
            this.viewModelMock.Setup(x => x.InitializeAsync(It.IsAny<IPackage>(), It.IsAny<IScope>(), It.IsAny<IPackageVersion>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

            this.treeViewModelMock.SetupGet(x => x.TreeNodes).Returns([]);
            this.treeViewModelMock.SetupGet(x => x.ExpandedValues).Returns(new HashSet<string>(StringComparer.Ordinal));
            this.treeViewModelMock.SetupGet(x => x.SearchText).Returns(string.Empty);
            this.treeViewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([]);

            this.context.Services.AddSingleton(this.viewModelMock.Object);
            this.context.Services.AddSingleton(this.treeViewModelMock.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyPackageContentsTabStates()
        {
            // Case 1: Missing required parameters renders empty markup
            var emptyTab = this.context.Render<PackageContentsTab>();
            Assert.That(emptyTab.Markup.Trim(), Is.Empty);

            // Case 2: Archive exceeding threshold displays size warning and download link
            this.viewModelMock.SetupGet(x => x.IsTooLarge).Returns(true);

            var tooLargeTab = this.context.Render<PackageContentsTab>(parameters => parameters
                .Add(x => x.Package, this.package)
                .Add(x => x.Owner, this.owner)
                .Add(x => x.PackageVersion, this.packageVersion));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tooLargeTab.Markup, Does.Contain("Package archive is too large to preview"));
                Assert.That(tooLargeTab.Markup, Does.Contain(ApiRoutes.GetPackageVersionDownloadRoute("starion", "ecss-mm-pwr", "1.3.0")));
            }

            // Case 3: Loading state displays loading indicator
            this.viewModelMock.SetupGet(x => x.IsTooLarge).Returns(false);
            this.viewModelMock.SetupGet(x => x.IsLoading).Returns(true);

            var loadingTab = this.context.Render<PackageContentsTab>(parameters => parameters
                .Add(x => x.Package, this.package)
                .Add(x => x.Owner, this.owner)
                .Add(x => x.PackageVersion, this.packageVersion));

            Assert.That(loadingTab.Markup, Does.Contain("Loading archive contents..."));

            // Case 4: Error state displays error alert
            this.viewModelMock.SetupGet(x => x.IsLoading).Returns(false);
            this.viewModelMock.SetupGet(x => x.ErrorMessage).Returns("Corrupted zip archive");

            var errorTab = this.context.Render<PackageContentsTab>(parameters => parameters
                .Add(x => x.Package, this.package)
                .Add(x => x.Owner, this.owner)
                .Add(x => x.PackageVersion, this.packageVersion));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(errorTab.Markup, Does.Contain("Unable to load archive contents"));
                Assert.That(errorTab.Markup, Does.Contain("Corrupted zip archive"));
            }
        }

        [Test]
        public async Task VerifyPackageContentsTabPopulatedAndSelection()
        {
            var readmeNode = new ArchiveTreeNode
            {
                Name = "README.md",
                FullPath = "README.md",
                IsDirectory = false,
                SizeInBytes = 128
            };

            var otherNode = new ArchiveTreeNode
            {
                Name = "main.sysml",
                FullPath = "main.sysml",
                IsDirectory = false,
                SizeInBytes = 256
            };

            var preview = new ArchiveFilePreviewModel
            {
                FileName = "README.md",
                FullPath = "README.md",
                PreviewKind = ArchiveFilePreviewKind.Markdown,
                RenderedHtml = "<p>Hello</p>",
                SizeInBytes = 128
            };

            this.viewModelMock.SetupProperty(x => x.SelectedNode, readmeNode);
            this.viewModelMock.SetupGet(x => x.TreeNodes).Returns([readmeNode, otherNode]);
            this.viewModelMock.SetupGet(x => x.TotalFileCount).Returns(2);
            this.viewModelMock.SetupGet(x => x.SelectedFilePreview).Returns(preview);

            this.treeViewModelMock.SetupProperty(x => x.SelectedNode);
            this.treeViewModelMock.SetupGet(x => x.TreeNodes).Returns([readmeNode, otherNode]);
            this.treeViewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([readmeNode, otherNode]);
            this.treeViewModelMock.Setup(x => x.Initialize(It.IsAny<IReadOnlyList<ArchiveTreeNode>>(), It.IsAny<ArchiveTreeNode>())).Callback<IReadOnlyList<ArchiveTreeNode>, ArchiveTreeNode>((_, initial) => this.treeViewModelMock.Object.SelectedNode = initial);

            // Case 1: Initial render initializes view model and displays archive header and tree
            var tab = this.context.Render<PackageContentsTab>(parameters => parameters
                .Add(x => x.Package, this.package)
                .Add(x => x.Owner, this.owner)
                .Add(x => x.PackageVersion, this.packageVersion));

            using (Assert.EnterMultipleScope())
            {
                this.viewModelMock.Verify(x => x.InitializeAsync(this.package, this.owner, this.packageVersion, It.IsAny<CancellationToken>()), Times.Once);
                Assert.That(tab.Markup, Does.Contain("ecss-mm-pwr-1.3.0.zip"));
                Assert.That(tab.Markup, Does.Contain("2 files"));
                Assert.That(tab.Markup, Does.Contain("sha256:abcdef..7890"));
                Assert.That(tab.Markup, Does.Contain("Read-only archive preview"));
                Assert.That(tab.Markup, Does.Contain("README.md"));
                Assert.That(tab.Markup, Does.Contain("main.sysml"));
            }

            // Case 2: Selecting a file in the archive tree updates ViewModel.SelectedNode
            var fileRow = tab.Find("span[title='main.sysml']").ParentElement!;
            Assert.That(fileRow, Is.Not.Null);

            await fileRow.ClickAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModelMock.Object.SelectedNode, Is.EqualTo(otherNode));
                this.viewModelMock.VerifySet(x => x.SelectedNode = otherNode, Times.Once);
            }
        }
    }
}
