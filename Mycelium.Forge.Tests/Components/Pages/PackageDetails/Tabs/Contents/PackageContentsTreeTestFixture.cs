// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTreeTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails.Tabs.Contents
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.ViewModels.PackageDetails;

    [TestFixture]
    public class PackageContentsTreeTestFixture
    {
        private BunitContext context;
        private Mock<IPackageContentsTreeViewModel> viewModelMock;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.viewModelMock = new Mock<IPackageContentsTreeViewModel>();
            this.viewModelMock.SetupProperty(x => x.SelectedNode);
            this.viewModelMock.SetupGet(x => x.TreeNodes).Returns([]);
            this.viewModelMock.SetupGet(x => x.ExpandedValues).Returns(new HashSet<string>(StringComparer.Ordinal));
            this.viewModelMock.SetupGet(x => x.SearchText).Returns(string.Empty);
            this.viewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([]);

            this.context.Services.AddSingleton(this.viewModelMock.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public async Task VerifyPackageContentsTreeStates()
        {
            var emptyTree = this.context.Render<PackageContentsTree>(parameters => parameters.Add(x => x.Nodes, []));

            var readmeNode = new ArchiveTreeNode { Name = "README.md", FullPath = "README.md", IsDirectory = false, SizeInBytes = 42 };

            this.viewModelMock.SetupGet(x => x.TreeNodes).Returns([readmeNode]);
            this.viewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([]);
            var noMatchTree = this.context.Render<PackageContentsTree>(parameters => parameters.Add(x => x.Nodes, [readmeNode]));

            this.viewModelMock.Setup(x => x.GetFilteredTreeNodes()).Returns([readmeNode]);
            ArchiveTreeNode selected = null!;

            var populatedTree = this.context.Render<PackageContentsTree>(parameters => parameters
                .Add(x => x.Nodes, [readmeNode])
                .Add(x => x.InitialSelectedNode, readmeNode)
                .Add(x => x.OnFileSelected, node => selected = node));

            var searchInput = populatedTree.FindComponent<BbInput>();
            await populatedTree.InvokeAsync(() => searchInput.Instance.ValueChanged.InvokeAsync("README"));

            var fileRow = populatedTree.Find("span[title='README.md']").ParentElement!;
            await fileRow.ClickAsync();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyTree.Markup, Does.Contain("Archive is empty."));
                Assert.That(noMatchTree.Markup, Does.Contain("No files match your filter."));
                Assert.That(populatedTree.Markup, Does.Contain("README.md"));
                Assert.That(selected, Is.EqualTo(readmeNode));
            }

            this.viewModelMock.VerifySet(x => x.SearchText = "README", Times.Once);
        }
    }
}
