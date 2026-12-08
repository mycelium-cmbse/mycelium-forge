// ------------------------------------------------------------------------------------------------
// <copyright file="ArchivePreviewCacheCleanupHostedServiceTestFixture.cs" company="Starion Group S.A.">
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
    using System.Threading;
    using System.Threading.Tasks;

    using Microsoft.Extensions.Logging;

    using Moq;

    using Mycelium.Forge.Services;

    [TestFixture]
    public class ArchivePreviewCacheCleanupHostedServiceTestFixture
    {
        private string cacheDirectory;
        private ArchivePreviewCacheCleanupHostedService hostedService;
        private Mock<ILogger<ArchivePreviewCacheCleanupHostedService>> loggerMock;

        [SetUp]
        public void SetUp()
        {
            this.cacheDirectory = Path.Combine(Path.GetTempPath(), PackageArchiveService.CacheDirectoryName);
            this.loggerMock = new Mock<ILogger<ArchivePreviewCacheCleanupHostedService>>();
            this.hostedService = new ArchivePreviewCacheCleanupHostedService(this.loggerMock.Object);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(this.cacheDirectory))
            {
                Directory.Delete(this.cacheDirectory, true);
            }
        }

        [Test]
        public async Task VerifyStartAsync()
        {
            // Case 1: Missing cache directory completes without throwing
            if (Directory.Exists(this.cacheDirectory))
            {
                Directory.Delete(this.cacheDirectory, true);
            }

            Assert.That(async () => await this.hostedService.StartAsync(CancellationToken.None), Throws.Nothing);

            // Case 2: Existing cache directory with leftover spooled archive is deleted
            Directory.CreateDirectory(this.cacheDirectory);
            var orphanFilePath = Path.Combine(this.cacheDirectory, $"{Guid.NewGuid():N}.archive");
            await File.WriteAllTextAsync(orphanFilePath, "leftover archive content");

            await this.hostedService.StartAsync(CancellationToken.None);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Directory.Exists(this.cacheDirectory), Is.False);
                Assert.That(File.Exists(orphanFilePath), Is.False);
            }
        }

        [Test]
        public async Task VerifyStopAsync()
        {
            Directory.CreateDirectory(this.cacheDirectory);
            var activeFilePath = Path.Combine(this.cacheDirectory, $"{Guid.NewGuid():N}.archive");
            await File.WriteAllTextAsync(activeFilePath, "active archive content");

            Assert.That(async () => await this.hostedService.StopAsync(CancellationToken.None), Throws.Nothing);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(Directory.Exists(this.cacheDirectory), Is.True);
                Assert.That(File.Exists(activeFilePath), Is.True);
            }
        }
    }
}
