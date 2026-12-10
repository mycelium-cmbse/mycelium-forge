// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class PackageVersionExtensionsTestFixture
    {
        [Test]
        public void VerifyGetVersion()
        {
            var version = new PackageVersion
            {
                Version = "1.3.0"
            };

            var resolvedVersion = version.GetVersion();
            var nullVersion = ((IPackageVersion)null!).GetVersion();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(resolvedVersion, Is.EqualTo("1.3.0"));
                Assert.That(nullVersion, Is.EqualTo(string.Empty));
            }
        }

        [Test]
        public void VerifyGetArchiveFileName()
        {
            var package = new Package
            {
                ShortName = "ecss-mm-pwr"
            };

            var emptyShortNamePackage = new Package
            {
                ShortName = string.Empty
            };

            var whitespaceShortNamePackage = new Package
            {
                ShortName = "   "
            };

            var versionWithExtension = new PackageVersion
            {
                Version = "1.3.0",
                FileExtension = "kpar"
            };

            var versionWithoutExtension = new PackageVersion
            {
                Version = "1.3.0",
                FileExtension = string.Empty
            };

            var versionWithWhitespaceExtension = new PackageVersion
            {
                Version = "1.3.0",
                FileExtension = "   "
            };

            var versionWithNullExtension = new PackageVersion
            {
                Version = "1.3.0",
                FileExtension = null!
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(versionWithExtension.GetArchiveFileName(package), Is.EqualTo("ecss-mm-pwr-1.3.0.kpar"));
                Assert.That(versionWithExtension.GetArchiveFileName("ecss-mm-pwr"), Is.EqualTo("ecss-mm-pwr-1.3.0.kpar"));
                Assert.That(versionWithoutExtension.GetArchiveFileName(package), Is.EqualTo("ecss-mm-pwr-1.3.0"));
                Assert.That(versionWithoutExtension.GetArchiveFileName("ecss-mm-pwr"), Is.EqualTo("ecss-mm-pwr-1.3.0"));
                Assert.That(versionWithWhitespaceExtension.GetArchiveFileName(package), Is.EqualTo("ecss-mm-pwr-1.3.0"));
                Assert.That(versionWithNullExtension.GetArchiveFileName("ecss-mm-pwr"), Is.EqualTo("ecss-mm-pwr-1.3.0"));
                Assert.That(((IPackageVersion)null!).GetArchiveFileName(package), Is.EqualTo(string.Empty));
                Assert.That(((IPackageVersion)null!).GetArchiveFileName("ecss-mm-pwr"), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName((IPackage)null!), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName(emptyShortNamePackage), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName(whitespaceShortNamePackage), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName((string)null!), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName(string.Empty), Is.EqualTo(string.Empty));
                Assert.That(versionWithExtension.GetArchiveFileName("   "), Is.EqualTo(string.Empty));
            }
        }

        [Test]
        public void VerifyGetDownloadLabel()
        {
            var versionWithExtension = new PackageVersion
            {
                FileExtension = "kpar"
            };

            var versionWithEmptyExtension = new PackageVersion
            {
                FileExtension = string.Empty
            };

            var versionWithWhitespaceExtension = new PackageVersion
            {
                FileExtension = "   "
            };

            var versionWithNullExtension = new PackageVersion
            {
                FileExtension = null!
            };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(versionWithExtension.GetDownloadLabel(), Is.EqualTo("Download kpar"));
                Assert.That(versionWithEmptyExtension.GetDownloadLabel(), Is.EqualTo("Download"));
                Assert.That(versionWithWhitespaceExtension.GetDownloadLabel(), Is.EqualTo("Download"));
                Assert.That(versionWithNullExtension.GetDownloadLabel(), Is.EqualTo("Download"));
                Assert.That(((IPackageVersion)null!).GetDownloadLabel(), Is.EqualTo("Download"));
            }
        }
    }
}
