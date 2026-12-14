// ------------------------------------------------------------------------------------------------
// <copyright file="ApiRoutesTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Common
{
    using Mycelium.Forge.Common;

    [TestFixture]
    public class ApiRoutesTestFixture
    {
        [Test]
        public void VerifyRouteConstants()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(ApiRoutes.Packages, Is.EqualTo("/api/v1/packages"));
                Assert.That(ApiRoutes.PackageVersionArtifact, Is.EqualTo("/{scope}/{name}/{version}/artifact"));
                Assert.That(ApiRoutes.PackageVersionRawFile, Is.EqualTo("/{scope}/{name}/{version}/raw"));
            }
        }

        [Test]
        public void VerifyGetPackageVersionArtifactRoute()
        {
            var standardRoute = ApiRoutes.GetPackageVersionArtifactRoute("starion", "ecss-mm-pwr", "1.3.0");
            var escapedVersionRoute = ApiRoutes.GetPackageVersionArtifactRoute("starion", "ecss-mm-pwr", "1.3.0+build.1");
            var escapedSegmentRoute = ApiRoutes.GetPackageVersionArtifactRoute("my scope", "pkg/name", "1.0.0-alpha.1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(standardRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/artifact"));
                Assert.That(escapedVersionRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0%2Bbuild.1/artifact"));
                Assert.That(escapedSegmentRoute, Is.EqualTo("/api/v1/packages/my%20scope/pkg%2Fname/1.0.0-alpha.1/artifact"));
            }
        }

        [Test]
        public void VerifyGetPackageVersionRawFileRoute()
        {
            var standardRoute = ApiRoutes.GetPackageVersionRawFileRoute("starion", "ecss-mm-pwr", "1.3.0", "docs/README.md");
            var escapedPathRoute = ApiRoutes.GetPackageVersionRawFileRoute("starion", "ecss-mm-pwr", "1.3.0", "dir/file name.txt");
            var escapedVersionRoute = ApiRoutes.GetPackageVersionRawFileRoute("starion", "ecss-mm-pwr", "1.3.0+build.1", "README.md");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(standardRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/raw?path=docs%2FREADME.md"));
                Assert.That(escapedPathRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/raw?path=dir%2Ffile%20name.txt"));
                Assert.That(escapedVersionRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0%2Bbuild.1/raw?path=README.md"));
            }
        }
    }
}
