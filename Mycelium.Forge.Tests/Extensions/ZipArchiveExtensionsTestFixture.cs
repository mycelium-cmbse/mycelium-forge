// ------------------------------------------------------------------------------------------------
// <copyright file="ZipArchiveExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using System.IO;
    using System.IO.Compression;

    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class ZipArchiveExtensionsTestFixture
    {
        [Test]
        public void VerifyFindArchiveEntry()
        {
            ZipArchive nullArchive = null!;
            Assert.That(nullArchive.FindArchiveEntry("README.md"), Is.Null);

            using var archiveStream = new MemoryStream();

            using (var writerArchive = new ZipArchive(archiveStream, ZipArchiveMode.Create, true))
            {
                writerArchive.CreateEntry("docs/");
                writerArchive.CreateEntry("docs\\guide.md");
                writerArchive.CreateEntry("README.md");
            }

            archiveStream.Position = 0;
            using var archive = new ZipArchive(archiveStream, ZipArchiveMode.Read);

            var whitespaceResult = archive.FindArchiveEntry("   ");
            var directoryResult = archive.FindArchiveEntry("docs");
            var slashNormalizedResult = archive.FindArchiveEntry("docs/guide.md");
            var rootResult = archive.FindArchiveEntry("README.md");
            var missingResult = archive.FindArchiveEntry("missing.txt");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(whitespaceResult, Is.Null);
                Assert.That(directoryResult, Is.Null);
                Assert.That(slashNormalizedResult, Is.Not.Null);
                Assert.That(slashNormalizedResult!.FullName, Is.EqualTo("docs\\guide.md"));
                Assert.That(rootResult, Is.Not.Null);
                Assert.That(rootResult!.FullName, Is.EqualTo("README.md"));
                Assert.That(missingResult, Is.Null);
            }
        }
    }
}
