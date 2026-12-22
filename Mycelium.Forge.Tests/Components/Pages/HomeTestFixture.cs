// ------------------------------------------------------------------------------------------------
// <copyright file="HomeTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages;
    using Mycelium.Forge.ViewModels.Home;
    using Mycelium.Forge.ViewModels.Rows;

    [TestFixture]
    public class HomeTestFixture
    {
        private BunitContext context;
        private Mock<IHomeViewModel> viewModelMock;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;

            this.viewModelMock = new Mock<IHomeViewModel>();

            var package = new Package { Name = "ECSS-MM-PWR", ShortName = "ecss-mm-pwr", Visibility = VisibilityKind.PUBLIC };
            var organization = new Organization { ShortName = "starion" };

            var versions = new List<PackageVersion>
            {
                new() { Version = "1.3.0", Listed = true, DownloadCount = 100 }
            };

            var packageType = new PackageType { Name = "SysML v2" };

            var relatedThings = new List<IThing> { organization, packageType };
            relatedThings.AddRange(versions);

            var packages = PackageRowViewModel.GenerateRows([package], relatedThings).ToList();

            this.viewModelMock.Setup(x => x.PackageCount).Returns(120);
            this.viewModelMock.Setup(x => x.VersionCount).Returns(450);
            this.viewModelMock.Setup(x => x.PublisherCount).Returns(35);
            this.viewModelMock.Setup(x => x.DownloadCount).Returns(15200);
            this.viewModelMock.Setup(x => x.StandardLibraries).Returns(packages);
            this.viewModelMock.Setup(x => x.RecentlyUpdated).Returns(packages);
            this.viewModelMock.Setup(x => x.MostUsed).Returns(packages);
            this.viewModelMock.Setup(x => x.ModelsFromOtherMbseTools).Returns(packages);

            this.context.Services.AddSingleton(this.viewModelMock.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyHomeRenders()
        {
            var homePage = this.context.Render<Home>();
            var markup = homePage.Markup;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(markup, Does.Contain("packages"));
                Assert.That(markup, Does.Contain("versions"));
                Assert.That(markup, Does.Contain("publishers"));
                Assert.That(markup, Does.Contain("downloads"));
            }
        }

        [Test]
        public void VerifyOnInitialized()
        {
            var homePage = this.context.Render<Home>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(homePage.Instance, Is.Not.Null);
                this.viewModelMock.Verify(x => x.InitializeViewModel(), Times.Once);
            }
        }

        [Test]
        public void VerifyDispose()
        {
            var homePage = this.context.Render<Home>();

            // Case 1: Disposing a ViewModelComponent with a non-IDisposable ViewModel succeeds
            Assert.That(() => homePage.Instance.Dispose(), Throws.Nothing);

            // Case 2: Subsequent Dispose calls remain safe
            Assert.That(() => homePage.Instance.Dispose(), Throws.Nothing);
        }
    }
}
