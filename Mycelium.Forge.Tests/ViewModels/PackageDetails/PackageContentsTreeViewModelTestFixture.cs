// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTreeViewModelTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.ViewModels.PackageDetails
{
    using System;
    using System.Collections.Generic;

    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.ViewModels.PackageDetails;

    [TestFixture]
    public class PackageContentsTreeViewModelTestFixture
    {
        private PackageContentsTreeViewModel viewModel;

        [SetUp]
        public void SetUp()
        {
            this.viewModel = new PackageContentsTreeViewModel();
        }

        [TearDown]
        public void TearDown()
        {
            this.viewModel.Dispose();
        }

        [Test]
        public void VerifyInitializeAndFiltering()
        {
            var guideFile = new ArchiveTreeNode { Name = "guide.md", FullPath = "docs/guide.md", IsDirectory = false };
            var apiFile = new ArchiveTreeNode { Name = "api.sysml", FullPath = "docs/api.sysml", IsDirectory = false };
            var docsDir = new ArchiveTreeNode { Name = "docs", FullPath = "docs", IsDirectory = true, FileCount = 2, Children = [guideFile, apiFile] };
            var readmeFile = new ArchiveTreeNode { Name = "README.md", FullPath = "README.md", IsDirectory = false };

            this.viewModel.Initialize([docsDir, readmeFile], readmeFile);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModel.TreeNodes, Has.Count.EqualTo(2));
                Assert.That(this.viewModel.SelectedNode, Is.EqualTo(readmeFile));
                Assert.That(this.viewModel.ExpandedValues, Does.Contain("docs"));
                Assert.That(this.viewModel.GetFilteredTreeNodes(), Has.Count.EqualTo(2));
            }

            this.viewModel.SearchText = "guide";
            var filtered = this.viewModel.GetFilteredTreeNodes();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filtered, Has.Count.EqualTo(1));
                Assert.That(filtered[0].Name, Is.EqualTo("docs"));
                Assert.That(filtered[0].FileCount, Is.EqualTo(1));
                Assert.That(filtered[0].Children, Has.Count.EqualTo(1));
                Assert.That(filtered[0].Children[0].Name, Is.EqualTo("guide.md"));
            }

            this.viewModel.SearchText = string.Empty;
            Assert.That(this.viewModel.GetFilteredTreeNodes(), Has.Count.EqualTo(2));

            this.viewModel.UpdateExpandedValues(new HashSet<string>(StringComparer.Ordinal) { "custom" });
            Assert.That(this.viewModel.ExpandedValues, Does.Contain("custom"));

            this.viewModel.UpdateExpandedValues(null!);
            Assert.That(this.viewModel.ExpandedValues, Is.Empty);
        }
    }
}
