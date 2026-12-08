// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreviewServiceTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Services
{
    using System;
    using System.Buffers.Binary;
    using System.IO;
    using System.IO.Compression;
    using System.Text;
    using System.Threading.Tasks;

    using ErrorOr;

    using Microsoft.Extensions.Logging;

    using Moq;

    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.Services;

    [TestFixture]
    public class ArchiveFilePreviewServiceTestFixture
    {
        private ArchiveFilePreviewService service;
        private string tempArchivePath;

        [SetUp]
        public void SetUp()
        {
            this.service = new ArchiveFilePreviewService(new Mock<ILogger<ArchiveFilePreviewService>>().Object);
            this.tempArchivePath = Path.Combine(Path.GetTempPath(), $"preview_test_{Guid.NewGuid():N}.zip");

            using var stream = File.Create(this.tempArchivePath);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

            WriteTextEntry(archive, "model/sample.afm", "<afm/>");
            WriteTextEntry(archive, "docs/readme.md", "# Title\n\nSome **bold** text.");
            WriteTextEntry(archive, "manifest.json", "{\"name\":\"forge\"}");
            WriteTextEntry(archive, "metadata.json", "{\"description\":\"Système <A&B> it's 1.0+build\"}");
            WriteTextEntry(archive, "large.txt", new string('A', 200));
            WriteBytesEntry(archive, "logo.png", [0x89, 0x50, 0x4E, 0x47]);
            WriteBytesEntry(archive, "archive.bin", [0x01, 0x02, 0x03]);
        }

        [TearDown]
        public void TearDown()
        {
            if (File.Exists(this.tempArchivePath))
            {
                File.Delete(this.tempArchivePath);
            }
        }

        [Test]
        public void VerifyFindDefaultDisplayableFile()
        {
            // Case 1: Finds preferred file across nested directories
            ArchiveTreeNode[] nodes =
            [
                new() { Name = "archive.bin", FullPath = "archive.bin", IsDirectory = false },
                new()
                {
                    Name = "nested",
                    FullPath = "nested",
                    IsDirectory = true,
                    Children =
                    [
                        new ArchiveTreeNode { Name = "README.md", FullPath = "nested/README.md", IsDirectory = false }
                    ]
                },
                new() { Name = ".meta.json", FullPath = ".meta.json", IsDirectory = false }
            ];

            var preferred = this.service.FindDefaultDisplayableFile(nodes);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(preferred, Is.Not.Null);
                Assert.That(preferred!.FullPath, Is.EqualTo("nested/README.md"));
            }

            // Case 2: Empty node list returns null
            var empty = this.service.FindDefaultDisplayableFile([]);
            Assert.That(empty, Is.Null);
        }

        [Test]
        public async Task VerifyReadFilePreviewAsync()
        {
            // Case 1: Missing archive file returns NotFound
            var missingArchive = await this.service.ReadFilePreviewAsync("nonexistent.zip", "model/sample.afm", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingArchive.IsError, Is.True);
                Assert.That(missingArchive.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
            }

            // Case 2: Missing entry returns NotFound
            var missingEntry = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "missing.txt", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(missingEntry.IsError, Is.True);
                Assert.That(missingEntry.FirstError.Type, Is.EqualTo(ErrorType.NotFound));
            }

            // Case 3: Plain text (.afm) entry returns Text preview
            var afmPreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "model/sample.afm", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(afmPreview.IsError, Is.False);
                Assert.That(afmPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Text));
                Assert.That(afmPreview.Value.Lines, Is.EqualTo((string[])["<afm/>"]));
            }

            // Case 4: Markdown entry returns raw Markdown content preview
            var markdownPreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "docs/readme.md", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(markdownPreview.IsError, Is.False);
                Assert.That(markdownPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Markdown));
                Assert.That(markdownPreview.Value.MarkdownContent, Is.EqualTo("# Title\n\nSome **bold** text."));
            }

            // Case 5: JSON entry returns pretty-printed Json preview
            var jsonPreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "manifest.json", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(jsonPreview.IsError, Is.False);
                Assert.That(jsonPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Json));
                Assert.That(jsonPreview.Value.Lines, Has.Count.GreaterThan(1));
            }

            // Case 5b: JSON entry preserves non-ASCII characters and &, <, >, ', + without Unicode escaping
            var metadataPreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "metadata.json", 1024);
            var metadataText = string.Join("\n", metadataPreview.Value.Lines);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(metadataPreview.IsError, Is.False);
                Assert.That(metadataPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Json));
                Assert.That(metadataText, Does.Contain("Système <A&B> it's 1.0+build"));
                Assert.That(metadataText, Does.Not.Contain("\\u00E8"));
                Assert.That(metadataText, Does.Not.Contain("\\u0026"));
            }

            // Case 6: Entry exceeding maxPreviewBytes via header length returns Unsupported
            var tooLargePreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "large.txt", 50);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(tooLargePreview.IsError, Is.False);
                Assert.That(tooLargePreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Unsupported));
                Assert.That(tooLargePreview.Value.UnsupportedReason, Is.EqualTo("This file exceeds the inline preview size limit. Open Raw to view or download it."));
            }

            // Case 7: Prevents zip bomb — spoofed uncompressed size header decompressing past maxPreviewBytes aborts and returns Unsupported
            var spoofedArchivePath = Path.Combine(Path.GetTempPath(), $"spoofed_preview_{Guid.NewGuid():N}.zip");
            await CreateSpoofedHeaderZipFileAsync(spoofedArchivePath, "bomb.txt", new string('B', 2048), 10);

            try
            {
                var spoofedPreview = await this.service.ReadFilePreviewAsync(spoofedArchivePath, "bomb.txt", 50);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(spoofedPreview.IsError, Is.False);
                    Assert.That(spoofedPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Unsupported));
                    Assert.That(spoofedPreview.Value.UnsupportedReason, Is.EqualTo("This file exceeds the inline preview size limit. Open Raw to view or download it."));
                }
            }
            finally
            {
                if (File.Exists(spoofedArchivePath))
                {
                    File.Delete(spoofedArchivePath);
                }
            }

            // Case 8: Image entry returns Image preview
            var imagePreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "logo.png", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(imagePreview.IsError, Is.False);
                Assert.That(imagePreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Image));
            }

            // Case 9: Unsupported binary extension returns Unsupported preview
            var unsupportedPreview = await this.service.ReadFilePreviewAsync(this.tempArchivePath, "archive.bin", 1024);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(unsupportedPreview.IsError, Is.False);
                Assert.That(unsupportedPreview.Value.PreviewKind, Is.EqualTo(ArchiveFilePreviewKind.Unsupported));
                Assert.That(unsupportedPreview.Value.UnsupportedReason, Is.EqualTo("This file type cannot be previewed inline. Open Raw to view or download it."));
            }

            // Case 10: Corrupt archive returns Failure error
            var corruptArchivePath = Path.Combine(Path.GetTempPath(), $"corrupt_preview_{Guid.NewGuid():N}.zip");
            await File.WriteAllTextAsync(corruptArchivePath, "not-a-valid-zip");

            try
            {
                var corruptPreview = await this.service.ReadFilePreviewAsync(corruptArchivePath, "model/sample.afm", 1024);

                using (Assert.EnterMultipleScope())
                {
                    Assert.That(corruptPreview.IsError, Is.True);
                    Assert.That(corruptPreview.FirstError.Type, Is.EqualTo(ErrorType.Failure));
                }
            }
            finally
            {
                if (File.Exists(corruptArchivePath))
                {
                    File.Delete(corruptArchivePath);
                }
            }
        }

        [Test]
        public void VerifyResolveRawContentType()
        {
            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.service.ResolveRawContentType(string.Empty), Is.EqualTo("application/octet-stream"));
                Assert.That(this.service.ResolveRawContentType("logo.png"), Is.EqualTo("image/png"));
                Assert.That(this.service.ResolveRawContentType("icon.svg"), Is.EqualTo("image/svg+xml"));
                Assert.That(this.service.ResolveRawContentType("model/sample.afm"), Is.EqualTo("text/plain; charset=utf-8"));
                Assert.That(this.service.ResolveRawContentType("archive.bin"), Is.EqualTo("application/octet-stream"));
            }
        }

        private static async Task CreateSpoofedHeaderZipFileAsync(string archivePath, string entryPath, string content, int spoofedUncompressedSize)
        {
            byte[] zipBytes;

            using (var memoryStream = new MemoryStream())
            {
                await using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
                {
                    var entry = archive.CreateEntry(entryPath, CompressionLevel.NoCompression);
                    await using var entryStream = await entry.OpenAsync();
                    var payload = Encoding.UTF8.GetBytes(content);
                    await entryStream.WriteAsync(payload);
                }

                zipBytes = memoryStream.ToArray();
            }

            var eocdOffset = zipBytes.Length - 22;

            if (BinaryPrimitives.ReadUInt32LittleEndian(zipBytes.AsSpan(eocdOffset, 4)) != 0x06054B50)
            {
                throw new InvalidOperationException("Unexpected ZIP End of Central Directory signature.");
            }

            var centralDirectoryOffset = BinaryPrimitives.ReadInt32LittleEndian(zipBytes.AsSpan(eocdOffset + 16, 4));

            if (BinaryPrimitives.ReadUInt32LittleEndian(zipBytes.AsSpan(0, 4)) != 0x04034B50)
            {
                throw new InvalidOperationException("Unexpected ZIP Local File Header signature.");
            }

            if (BinaryPrimitives.ReadUInt32LittleEndian(zipBytes.AsSpan(centralDirectoryOffset, 4)) != 0x02014B50)
            {
                throw new InvalidOperationException("Unexpected ZIP Central Directory Header signature.");
            }

            BinaryPrimitives.WriteInt32LittleEndian(zipBytes.AsSpan(22, 4), spoofedUncompressedSize);
            BinaryPrimitives.WriteInt32LittleEndian(zipBytes.AsSpan(centralDirectoryOffset + 24, 4), spoofedUncompressedSize);

            await File.WriteAllBytesAsync(archivePath, zipBytes);
        }

        private static void WriteTextEntry(ZipArchive archive, string path, string content)
        {
            WriteBytesEntry(archive, path, Encoding.UTF8.GetBytes(content));
        }

        private static void WriteBytesEntry(ZipArchive archive, string path, byte[] bytes)
        {
            var entry = archive.CreateEntry(path);
            using var stream = entry.Open();
            stream.Write(bytes, 0, bytes.Length);
        }
    }
}
