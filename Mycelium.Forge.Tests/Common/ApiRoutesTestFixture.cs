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
        public void VerifyGetPackageVersionDownloadRoute()
        {
            var standardRoute = ApiRoutes.GetPackageVersionDownloadRoute("starion", "ecss-mm-pwr", "1.3.0");
            var escapedRoute = ApiRoutes.GetPackageVersionDownloadRoute("starion", "ecss-mm-pwr", "1.3.0+build.1");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(standardRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/download"));
                Assert.That(escapedRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0%2Bbuild.1/download"));
            }
        }

        [Test]
        public void VerifyGetPackageVersionRawFileRoute()
        {
            var standardRoute = ApiRoutes.GetPackageVersionRawFileRoute("starion", "ecss-mm-pwr", "1.3.0", "docs/README.md");
            var escapedRoute = ApiRoutes.GetPackageVersionRawFileRoute("starion", "ecss-mm-pwr", "1.3.0", "dir/file name.txt");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(standardRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/raw?path=docs%2FREADME.md"));
                Assert.That(escapedRoute, Is.EqualTo("/api/v1/packages/starion/ecss-mm-pwr/1.3.0/raw?path=dir%2Ffile%20name.txt"));
            }
        }
    }
}
