// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveTreeItemTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails.Tabs.Contents
{
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents;
    using Mycelium.Forge.Models.PackageDetails;

    [TestFixture]
    public class ArchiveTreeItemTestFixture
    {
        private BunitContext context;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyArchiveTreeItemRenderingAndSelection()
        {
            var fileNode = new ArchiveTreeNode
            {
                Name = "guide.md",
                FullPath = "docs/guide.md",
                IsDirectory = false,
                SizeInBytes = 256
            };

            var dirNode = new ArchiveTreeNode
            {
                Name = "docs",
                FullPath = "docs",
                IsDirectory = true,
                FileCount = 1,
                Children = [fileNode]
            };

            ArchiveTreeNode clickedNode = null!;
            var clickCount = 0;

            var tree = this.context.Render<BbTreeView<object>>(parameters => parameters
                .Add(x => x.AriaLabel, "Test tree")
                .Add(x => x.ExpandedValues, ["docs"])
                .AddChildContent(builder =>
                {
                    builder.OpenComponent<ArchiveTreeItem>(0);
                    builder.AddComponentParameter(1, nameof(ArchiveTreeItem.Node), dirNode);
                    builder.AddComponentParameter(2, nameof(ArchiveTreeItem.SelectedNode), fileNode);

                    builder.AddComponentParameter(3, nameof(ArchiveTreeItem.OnFileClicked), EventCallback.Factory.Create<ArchiveTreeNode>(this, node =>
                    {
                        clickedNode = node;
                        clickCount++;
                    }));

                    builder.CloseComponent();
                }));

            // Clicking directory does not fire OnFileClicked
            tree.Find("span[title='docs']").ParentElement!.Click();
            Assert.That(clickCount, Is.Zero);

            // Clicking file fires OnFileClicked
            tree.Find("span[title='docs/guide.md']").ParentElement!.Click();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(clickCount, Is.EqualTo(1));
                Assert.That(clickedNode, Is.EqualTo(fileNode));
            }

            // Keyboard Enter on file fires OnFileClicked
            var fileTreeItem = tree.Find("span[title='docs/guide.md']").Closest("[role='treeitem']")!;
            fileTreeItem.KeyDown("Enter");
            fileTreeItem.KeyDown(" ");
            fileTreeItem.KeyDown("Escape");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(clickCount, Is.EqualTo(3));
                Assert.That(tree.Markup, Does.Contain("1 file"));
                Assert.That(tree.Markup, Does.Contain("bg-primary/10 text-primary"));
            }
        }
    }
}
