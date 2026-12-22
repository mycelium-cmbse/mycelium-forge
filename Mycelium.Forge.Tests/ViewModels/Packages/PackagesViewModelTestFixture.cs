// ------------------------------------------------------------------------------------------------
// <copyright file="PackagesViewModelTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.ViewModels.Packages
{
    using System.Linq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.Package;
    using Mycelium.Forge.ViewModels.Packages;

    [TestFixture]
    public class PackagesViewModelTestFixture
    {
        private PackagesViewModel viewModel;

        [SetUp]
        public void SetUp()
        {
            this.viewModel = new PackagesViewModel();
        }

        [Test]
        public void VerifyApplyFacetFilters()
        {
            this.viewModel.InitializeViewModel(string.Empty, PackageSortOption.Relevance, false);

            var formatFacet = this.viewModel.Facets.Find(f => f.Property == nameof(PackageModel.Format));

            if (formatFacet != null)
            {
                formatFacet.IsChecked = true;
            }

            var kindFacet = this.viewModel.Facets.Find(f => f.Property == "Kind");

            if (kindFacet != null)
            {
                kindFacet.IsChecked = true;
            }

            var publisherFacet = this.viewModel.Facets.Find(f => f.Property == nameof(PackageModel.Publisher));

            if (publisherFacet != null)
            {
                publisherFacet.IsChecked = true;
            }

            var categoryFacet = this.viewModel.Facets.Find(f => f.Property == "Category");

            if (categoryFacet != null)
            {
                categoryFacet.IsChecked = true;
            }

            var tagsFacet = this.viewModel.Facets.Find(f => f.Property == nameof(PackageModel.Tags));

            if (tagsFacet != null)
            {
                tagsFacet.IsChecked = true;
            }

            var metamodelFacet = this.viewModel.Facets.Find(f => f.Property == "Metamodel");

            if (metamodelFacet != null)
            {
                metamodelFacet.IsChecked = true;
            }

            var licenseFacet = this.viewModel.Facets.Find(f => f.Property == nameof(PackageModel.License));

            if (licenseFacet != null)
            {
                licenseFacet.IsChecked = true;
            }

            this.viewModel.Search();

            Assert.That(this.viewModel.PackageResults, Is.Not.Null);

            // Metamodel facet filtering: ECSS-E-TM-10-25 Annex C
            this.viewModel.Facets.ForEach(facet => facet.IsChecked = false);
            var ecssMetamodelFacet = this.viewModel.Facets.Find(facet => facet.Property == "Metamodel" && facet.Label == PackageFormatConstants.EcssETm1025AnnexC);
            Assert.That(ecssMetamodelFacet, Is.Not.Null);
            ecssMetamodelFacet!.IsChecked = true;
            this.viewModel.Search();
            var ecssResults = this.viewModel.PackageResults;

            // Metamodel facet filtering: Capella
            this.viewModel.Facets.ForEach(facet => facet.IsChecked = false);
            var capellaMetamodelFacet = this.viewModel.Facets.Find(facet => facet.Property == "Metamodel" && facet.Label == PackageFormatConstants.Capella);
            Assert.That(capellaMetamodelFacet, Is.Not.Null);
            capellaMetamodelFacet!.IsChecked = true;
            this.viewModel.Search();
            var capellaResults = this.viewModel.PackageResults;

            // Metamodel facet filtering: SysML v2 (2025-02)
            this.viewModel.Facets.ForEach(facet => facet.IsChecked = false);
            var sysmlMetamodelFacet = this.viewModel.Facets.Find(facet => facet.Property == "Metamodel" && facet.Label == "SysML v2 (2025-02)");
            Assert.That(sysmlMetamodelFacet, Is.Not.Null);
            sysmlMetamodelFacet!.IsChecked = true;
            this.viewModel.Search();
            var sysmlResults = this.viewModel.PackageResults;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(ecssResults, Has.Count.EqualTo(1));
                Assert.That(ecssResults[0].Name, Is.EqualTo("CDP4-COMET-Core"));
                Assert.That(ecssResults[0].Format, Is.EqualTo(PackageFormatConstants.EcssETm1025AnnexC));
                Assert.That(capellaResults, Has.Count.EqualTo(1));
                Assert.That(capellaResults[0].Name, Is.EqualTo("Capella-System-Template"));
                Assert.That(capellaResults[0].Format, Is.EqualTo(PackageFormatConstants.Capella));
                Assert.That(sysmlResults, Has.Count.EqualTo(2));
                Assert.That(sysmlResults, Has.All.Property(nameof(PackageModel.Format)).EqualTo(PackageFormatConstants.SysMlV2));
            }
        }

        [Test]
        public void VerifyInitializeViewModel()
        {
            this.viewModel.InitializeViewModel(string.Empty, PackageSortOption.Relevance, false);

            var metamodelLabels = this.viewModel.Facets
                .Where(facet => facet.Property == "Metamodel")
                .Select(facet => facet.Label)
                .ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.viewModel.Facets, Has.Count.GreaterThan(0));
                Assert.That(this.viewModel.PackageResults, Has.Count.GreaterThan(0));
                Assert.That(metamodelLabels, Is.EquivalentTo(["SysML v2 (2025-02)", PackageFormatConstants.Capella, PackageFormatConstants.EcssETm1025AnnexC]));
            }
        }

        [Test]
        public void VerifySearch()
        {
            this.viewModel.InitializeViewModel(string.Empty, PackageSortOption.Relevance, false);

            this.viewModel.Search("ECSS");
            var queryCount = this.viewModel.PackageResults.Count;

            this.viewModel.Search(string.Empty, PackageSortOption.Downloads);
            var downloadsSorted = this.viewModel.PackageResults;

            this.viewModel.Search(string.Empty, PackageSortOption.Alphabetical);
            var alphaSorted = this.viewModel.PackageResults;

            this.viewModel.Search(string.Empty, PackageSortOption.RecentlyUpdated);
            var recentSorted = this.viewModel.PackageResults;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(queryCount, Is.GreaterThan(0));
                Assert.That(downloadsSorted, Has.Count.GreaterThan(0));
                Assert.That(alphaSorted, Has.Count.GreaterThan(0));
                Assert.That(recentSorted, Has.Count.GreaterThan(0));
            }
        }
    }
}
