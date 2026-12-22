// ------------------------------------------------------------------------------------------------
// <copyright file="PackageRowViewModelTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.ViewModels.Rows
{
    using System;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.ViewModels.Rows;

    [TestFixture]
    public class PackageRowViewModelTestFixture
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

            var packageType = new PackageType
            {
                Id = Guid.NewGuid(),
                Name = "SysML v2"
            };

            var package = new Package
            {
                Id = Guid.NewGuid(),
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr",
                Owner = organization.Id,
                PackageType = packageType.Id,
                CreatedAt = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var olderHigherSemver = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "2.0.0",
                Listed = true,
                PublicationDate = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var newerLowerSemver = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "1.5.0",
                Listed = true,
                PublicationDate = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            var unlistedHighestSemver = new PackageVersion
            {
                Id = Guid.NewGuid(),
                Owner = package.Id,
                Version = "3.0.0",
                Listed = false,
                PublicationDate = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc)
            };

            // Case 1: Latest listed version is selected by semantic version descending independent of publication date
            var rows = PackageRowViewModel.GenerateRows([package], [organization, packageType, newerLowerSemver, unlistedHighestSemver, olderHigherSemver]);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(rows, Has.Count.EqualTo(1));
                Assert.That(rows[0].Publisher, Is.EqualTo("@starion"));
                Assert.That(rows[0].Format, Is.EqualTo("SysML v2"));
                Assert.That(rows[0].Version, Is.EqualTo("2.0.0"));
                Assert.That(rows[0].LatestPublicationDate, Is.EqualTo(olderHigherSemver.PublicationDate));
            }
        }
    }
}
