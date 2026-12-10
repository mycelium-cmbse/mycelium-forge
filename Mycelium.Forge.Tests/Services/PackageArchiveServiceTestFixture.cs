// ------------------------------------------------------------------------------------------------
// <copyright file="PackageArchiveServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Services
{
    using System;
    using System.IO;
    using System.IO.Compression;
    using System.Threading;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using Moq;

    using Mycelium.Forge.Services;
    using Mycelium.Forge.Storage.Stores;

    [TestFixture]
    public class PackageArchiveServiceTestFixture
    {
        private Mock<IArtifactStore> artifactStoreMock;
        private Mock<ILogger<PackageArchiveService>> loggerMock;
        private PackageArchiveService service;

        [SetUp]
        public void SetUp()
        {
            this.artifactStoreMock = new Mock<IArtifactStore>();
            this.loggerMock = new Mock<ILogger<PackageArchiveService>>();
            this.service = new PackageArchiveService(this.artifactStoreMock.Object, this.loggerMock.Object);
        }

        [Test]
        public async Task VerifySpoolArchiveToTempFileAsync()
        {
            // Case 1: Empty content hash returns validation error
            var emptyHashResult = await this.service.SpoolArchiveToTempFileAsync("   ");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(emptyHashResult.IsError, Is.True);
                Assert.That(emptyHashResult.FirstError.Type, Is.EqualTo(ErrorType.Validation));
            }

            // Case 2: ArtifactStore error propagates
            this.artifactStoreMock
                .Setup(x => x.GetArtifactAsync("missinghash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(Error.NotFound(description: "Not found"));

            var notFoundResult = await this.service.SpoolArchiveToTempFileAsync("missinghash");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(notFoundResult.IsError, Is.True);
                Assert.That(notFoundResult.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
            }

            // Case 3: Stream copy error returns failure and cleans up partial file
            var failingStreamMock = new Mock<Stream>();

            failingStreamMock
                .Setup(x => x.CopyToAsync(It.IsAny<Stream>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new IOException("Read failure"));

            this.artifactStoreMock
                .Setup(x => x.GetArtifactAsync("failinghash", It.IsAny<CancellationToken>()))
                .ReturnsAsync(failingStreamMock.Object);

            var failingResult = await this.service.SpoolArchiveToTempFileAsync("failinghash");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(failingResult.IsError, Is.True);
                Assert.That(failingResult.FirstError.Type, Is.EqualTo(ErrorType.Failure));
            }

            // Case 4: Cancellation throws OperationCanceledException and cleans up partial file
            using (var cancellationTokenSource = new CancellationTokenSource())
            {
                await cancellationTokenSource.CancelAsync();

                this.artifactStoreMock
                    .Setup(x => x.GetArtifactAsync("cancelledhash", It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new MemoryStream(CreateSampleZipBytes()));

                Assert.That(async () => await this.service.SpoolArchiveToTempFileAsync("cancelledhash", cancellationTokenSource.Token), Throws.InstanceOf<OperationCanceledException>());
            }

            // Case 5: Valid spool writes file to disk
            var zipBytes = CreateSampleZipBytes();

            this.artifactStoreMock
                .Setup(x => x.GetArtifactAsync("abcdef1234", It.IsAny<CancellationToken>()))
                .ReturnsAsync(new MemoryStream(zipBytes));

            var validResult = await this.service.SpoolArchiveToTempFileAsync("abcdef1234");

            try
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(validResult.IsError, Is.False);
                    Assert.That(File.Exists(validResult.Value), Is.True);
                    Assert.That(await File.ReadAllBytesAsync(validResult.Value), Is.EqualTo(zipBytes));
                }
            }
            finally
            {
                if (!validResult.IsError)
                {
                    this.service.CleanupTempFile(validResult.Value);
                }
            }
        }

        [Test]
        public void VerifyCleanupTempFile()
        {
            // Case 1: Whitespace and missing file paths are ignored safely
            this.service.CleanupTempFile("   ");
            this.service.CleanupTempFile(Path.Combine(Path.GetTempPath(), $"missing_{Guid.NewGuid():N}.archive"));

            // Case 2: Existing temp file is deleted
            var tempFilePath = Path.Combine(Path.GetTempPath(), $"cleanup_{Guid.NewGuid():N}.archive");
            File.WriteAllText(tempFilePath, "temp");

            Assert.That(File.Exists(tempFilePath), Is.True);

            this.service.CleanupTempFile(tempFilePath);

            Assert.That(File.Exists(tempFilePath), Is.False);
        }

        [Test]
        public async Task VerifyReadArchiveTreeAsync()
        {
            // Case 1: Missing archive path returns NotFound
            var missingResult = await this.service.ReadArchiveTreeAsync(Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.zip"));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingResult.IsError, Is.True);
                Assert.That(missingResult.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
            }

            // Case 2: Corrupt archive returns Validation error
            var corruptPath = Path.Combine(Path.GetTempPath(), $"corrupt_{Guid.NewGuid():N}.zip");
            await File.WriteAllTextAsync(corruptPath, "corrupt-data");

            try
            {
                var corruptResult = await this.service.ReadArchiveTreeAsync(corruptPath);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(corruptResult.IsError, Is.True);
                    Assert.That(corruptResult.FirstError.Type, Is.EqualTo(ErrorType.Validation));
                }
            }
            finally
            {
                this.service.CleanupTempFile(corruptPath);
            }

            // Case 3: Valid archive returns sorted tree nodes and total file count
            var validPath = Path.Combine(Path.GetTempPath(), $"valid_{Guid.NewGuid():N}.zip");
            await File.WriteAllBytesAsync(validPath, CreateSampleZipBytes());

            try
            {
                var validResult = await this.service.ReadArchiveTreeAsync(validPath);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(validResult.IsError, Is.False);
                    Assert.That(validResult.Value.TotalFileCount, Is.EqualTo(2));
                    Assert.That(validResult.Value.Nodes, Has.Count.EqualTo(2));
                    Assert.That(validResult.Value.Nodes[0].IsDirectory, Is.True);
                    Assert.That(validResult.Value.Nodes[0].Name, Is.EqualTo("docs"));
                    Assert.That(validResult.Value.Nodes[0].FileCount, Is.EqualTo(1));
                    Assert.That(validResult.Value.Nodes[1].Name, Is.EqualTo("README.md"));
                }
            }
            finally
            {
                this.service.CleanupTempFile(validPath);
            }
        }

        private static byte[] CreateSampleZipBytes()
        {
            using var stream = new MemoryStream();

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                archive.CreateEntry("docs/");

                var guideEntry = archive.CreateEntry("docs\\guide.md");

                using (var writer = new StreamWriter(guideEntry.Open()))
                {
                    writer.Write("# Guide");
                }

                var readmeEntry = archive.CreateEntry("README.md");

                using (var writer = new StreamWriter(readmeEntry.Open()))
                {
                    writer.Write("# Readme");
                }
            }

            return stream.ToArray();
        }
    }
}
