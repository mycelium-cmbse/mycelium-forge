// ------------------------------------------------------------------------------------------------
// <copyright file="PackageOverviewTabTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Components.Pages.PackageDetails.Tabs
{
    using System;
    using System.Threading.Tasks;

    using BlazorBlueprint.Components;
    using BlazorBlueprint.Primitives.Extensions;

    using Bunit;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.PackageDetails.Tabs;

    /// <summary>
    /// Test fixture for <see cref="PackageOverviewTab" /> component.
    /// </summary>
    [TestFixture]
    public class PackageOverviewTabTestFixture
    {
        private BunitContext context;

        /// <summary>
        /// Sets up the test context before each test execution.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();

            this.context.Services.AddBlazorBlueprintPrimitives();
            this.context.Services.AddBlazorBlueprintComponents();
            this.context.JSInterop.Mode = JSRuntimeMode.Loose;
        }

        /// <summary>
        /// Tears down the test context after each test execution.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous tear down.</returns>
        [TearDown]
        public async Task TearDown()
        {
            await this.context.DisposeAsync();
        }

        [Test]
        public void VerifyPackageOverviewTabRendering()
        {
            var package = new Package
            {
                Id = Guid.NewGuid(),
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr"
            };

            var nullVersionComponent = this.context.Render<PackageOverviewTab>(parameters =>
            {
                parameters.Add(x => x.Package, package);
                parameters.Add(x => x.Version, null!);
            });

            Assert.That(nullVersionComponent.Markup.Trim(), Has.Length.LessThan(5));

            var version = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "1.3.0",
                Readme = "# Overview\n\nPower subsystem library.\n\n- Feature 1"
            };

            var populatedComponent = this.context.Render<PackageOverviewTab>(parameters =>
            {
                parameters.Add(x => x.Package, package);
                parameters.Add(x => x.Version, version);
            });

            var populatedMarkup = populatedComponent.Markup;

            using (Assert.EnterMultipleScope())
            {
                Assert.That(populatedComponent.Instance.HasReadme, Is.True);
                Assert.That(populatedMarkup, Does.Contain("<h1"));
                Assert.That(populatedMarkup, Does.Contain("Overview</h1>"));
                Assert.That(populatedMarkup, Does.Contain("Power subsystem library."));
                Assert.That(populatedMarkup, Does.Contain("<li>Feature 1</li>"));
                Assert.That(populatedMarkup, Does.Not.Contain("No README"));
            }

            version.Readme = null;

            var nullReadmeComponent = this.context.Render<PackageOverviewTab>(parameters =>
            {
                parameters.Add(x => x.Package, package);
                parameters.Add(x => x.Version, version);
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullReadmeComponent.Instance.HasReadme, Is.False);
                Assert.That(nullReadmeComponent.Markup, Does.Contain("No README"));
                Assert.That(nullReadmeComponent.Markup, Does.Contain("This release does not include a README."));
            }

            version.Readme = "   ";

            var whitespaceReadmeComponent = this.context.Render<PackageOverviewTab>(parameters =>
            {
                parameters.Add(x => x.Package, package);
                parameters.Add(x => x.Version, version);
            });

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whitespaceReadmeComponent.Instance.HasReadme, Is.False);
                Assert.That(whitespaceReadmeComponent.Markup, Does.Contain("No README"));
            }
        }
    }
}
