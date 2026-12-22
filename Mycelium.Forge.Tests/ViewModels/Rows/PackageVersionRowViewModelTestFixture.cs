// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionRowViewModelTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.ViewModels.Rows
{
    using System;
    using System.Linq;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.ViewModels.Rows;

    [TestFixture]
    public class PackageVersionRowViewModelTestFixture
    {
        [Test]
        public void VerifyGenerateRows()
        {
            var organization = new Organization
            {
                Id = Guid.NewGuid(),
                Name = "Starion Group",
                ShortName = "starion"
            };

            var package = new Package
            {
                Id = Guid.NewGuid(),
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr",
                Owner = organization.Id
            };

            var packageWithoutOwner = new Package
            {
                Id = Guid.NewGuid(),
                Name = "Orphan Package",
                ShortName = "orphan-package",
                Owner = Guid.NewGuid()
            };

            var olderPublicationHighSemver = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "2.0.0",
                PublicationDate = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                SizeInBytes = 4096,
                Listed = true,
                ReleaseNotes = "Major release notes"
            };

            var newerPublicationLowSemver = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "1.5.0",
                PublicationDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                SizeInBytes = 2048,
                Listed = false,
                ReleaseNotes = "   "
            };

            var versionWithoutOwner = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = packageWithoutOwner.Id,
                Version = "1.2.0",
                PublicationDate = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                SizeInBytes = 1024,
                Listed = true,
                ReleaseNotes = string.Empty
            };

            var versionWithoutPackage = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = Guid.NewGuid(),
                Version = "1.0.0",
                PublicationDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                SizeInBytes = 512,
                Listed = true,
                ReleaseNotes = null!
            };

            // Case 1: Versions are ordered by semantic version descending independent of publication date with metadata and download URLs
            var rows = PackageVersionRowViewModel.GenerateRows([newerPublicationLowSemver, olderPublicationHighSemver], [organization, package]).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Has.Count.EqualTo(2));

                Assert.That(rows[0].Id, Is.EqualTo(olderPublicationHighSemver.Id));
                Assert.That(rows[0].Version, Is.EqualTo("2.0.0"));
                Assert.That(rows[0].PublicationDate, Is.EqualTo(olderPublicationHighSemver.PublicationDate));
                Assert.That(rows[0].SizeInBytes, Is.EqualTo(4096));
                Assert.That(rows[0].Listed, Is.True);
                Assert.That(rows[0].ReleaseNotes, Is.EqualTo("Major release notes"));
                Assert.That(rows[0].HasReleaseNotes, Is.True);
                Assert.That(rows[0].IsLatest, Is.True);
                Assert.That(rows[0].IsValidated, Is.True);
                Assert.That(rows[0].DependentCount, Is.Zero);
                Assert.That(rows[0].DownloadUrl, Is.EqualTo(ApiRoutes.GetPackageVersionArtifactRoute("starion", "ecss-mm-pwr", "2.0.0")));

                Assert.That(rows[1].Id, Is.EqualTo(newerPublicationLowSemver.Id));
                Assert.That(rows[1].Version, Is.EqualTo("1.5.0"));
                Assert.That(rows[1].Listed, Is.False);
                Assert.That(rows[1].HasReleaseNotes, Is.False);
                Assert.That(rows[1].IsLatest, Is.False);
                Assert.That(rows[1].IsValidated, Is.True);
                Assert.That(rows[1].DownloadUrl, Is.EqualTo(ApiRoutes.GetPackageVersionArtifactRoute("starion", "ecss-mm-pwr", "1.5.0")));
            }

            // Case 2: Versions without matching owner or package produce empty download URL and false HasReleaseNotes for empty or null notes
            var missingMetadataRows = PackageVersionRowViewModel.GenerateRows([versionWithoutPackage, versionWithoutOwner], [organization, packageWithoutOwner]).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingMetadataRows, Has.Count.EqualTo(2));

                Assert.That(missingMetadataRows[0].Id, Is.EqualTo(versionWithoutOwner.Id));
                Assert.That(missingMetadataRows[0].Version, Is.EqualTo("1.2.0"));
                Assert.That(missingMetadataRows[0].HasReleaseNotes, Is.False);
                Assert.That(missingMetadataRows[0].IsLatest, Is.True);
                Assert.That(missingMetadataRows[0].IsValidated, Is.True);
                Assert.That(missingMetadataRows[0].DownloadUrl, Is.Empty);

                Assert.That(missingMetadataRows[1].Id, Is.EqualTo(versionWithoutPackage.Id));
                Assert.That(missingMetadataRows[1].Version, Is.EqualTo("1.0.0"));
                Assert.That(missingMetadataRows[1].HasReleaseNotes, Is.False);
                Assert.That(missingMetadataRows[1].IsLatest, Is.False);
                Assert.That(missingMetadataRows[1].IsValidated, Is.True);
                Assert.That(missingMetadataRows[1].DownloadUrl, Is.Empty);
            }

            // Case 3: Null things collection generates rows safely with empty download URL
            var nullThingsRows = PackageVersionRowViewModel.GenerateRows([olderPublicationHighSemver], null!).ToList();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(nullThingsRows, Has.Count.EqualTo(1));
                Assert.That(nullThingsRows[0].IsLatest, Is.True);
                Assert.That(nullThingsRows[0].IsValidated, Is.True);
                Assert.That(nullThingsRows[0].DownloadUrl, Is.Empty);
            }
        }
    }
}
