// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreviewService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using System.IO.Compression;
    using System.Text;
    using System.Text.Json;

    using ErrorOr;

    using Ganss.Xss;

    using Markdig;

    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Provides preview selection, loading, formatting, and raw content-type resolution for package archive entries.
    /// </summary>
    public class ArchiveFilePreviewService : IArchiveFilePreviewService
    {
        /// <summary>
        /// The chunk size in bytes used when streaming archive entries into memory.
        /// </summary>
        private const int EntryReadBufferSize = 16 * 1024;

        /// <summary>
        /// The upper bound in bytes for the initial <see cref="MemoryStream" /> capacity allocation.
        /// </summary>
        private const int MaxInitialMemoryStreamCapacity = 64 * 1024;

        /// <summary>
        /// The serializer options used when pretty-printing JSON archive entries.
        /// </summary>
        private static readonly JsonSerializerOptions IndentedJsonOptions = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// The Markdown pipeline configured with HTML disabled for safe inline rendering.
        /// </summary>
        /// <remarks>
        /// After ticket #232, remove the Markdig usage and replace with the ForgeMarkdown component.
        /// </remarks>
        private static readonly MarkdownPipeline SafeMarkdownPipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().DisableHtml().Build();

        /// <summary>
        /// The mapping of inline <see cref="ArchiveFilePreviewKind" /> values to their supported file extensions.
        /// </summary>
        private static readonly Dictionary<ArchiveFilePreviewKind, HashSet<string>> ExtensionPreviewKinds = new()
        {
            {
                ArchiveFilePreviewKind.Json,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".json"
                }
            },
            {
                ArchiveFilePreviewKind.Markdown,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".md",
                    ".markdown"
                }
            },
            {
                ArchiveFilePreviewKind.Image,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".png",
                    ".jpg",
                    ".jpeg",
                    ".gif",
                    ".webp",
                    ".svg"
                }
            },
            {
                ArchiveFilePreviewKind.Text,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    ".sysml",
                    ".kerml",
                    ".capella",
                    ".aird",
                    ".afm",
                    ".project",
                    ".txt",
                    ".xml",
                    ".xmi",
                    ".yaml",
                    ".yml",
                    ".csv",
                    ".tsv",
                    ".sha256",
                    ".toml",
                    ".ini",
                    ".cfg",
                    ".conf",
                    ".properties",
                    ".html",
                    ".htm",
                    ".css",
                    ".js",
                    ".ts",
                    ".cs",
                    ".py",
                    ".sh",
                    ".bat",
                    ".ps1",
                    ".sql",
                    ".graphql",
                    ".proto",
                    ".env",
                    ".gitignore",
                    ".gitattributes"
                }
            }
        };

        /// <summary>
        /// The set of extensionless file names recognized as plain text previews.
        /// </summary>
        private static readonly HashSet<string> KnownTextFileNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "LICENSE",
            "NOTICE",
            "README",
            "CHANGELOG",
            "AUTHORS",
            "Makefile",
            "Dockerfile"
        };

        /// <summary>
        /// The ordered list of preferred entry names when selecting the initial file to preview.
        /// </summary>
        private static readonly string[] PreferredDefaultFileNames =
        [
            "kerml.project.json",
            ".project.json",
            ".project",
            "README.md",
            ".meta.json"
        ];

        /// <summary>
        /// The mapping of supported image file extensions to their MIME types for raw responses.
        /// </summary>
        private static readonly Dictionary<string, string> ImageMimeTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            { ".png", "image/png" },
            { ".jpg", "image/jpeg" },
            { ".jpeg", "image/jpeg" },
            { ".gif", "image/gif" },
            { ".webp", "image/webp" },
            { ".svg", "image/svg+xml" }
        };

        /// <summary>
        /// The (injected) <see cref="ILogger{ArchiveFilePreviewService}" /> used for diagnostic logging.
        /// </summary>
        private readonly ILogger<ArchiveFilePreviewService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ArchiveFilePreviewService" /> class.
        /// </summary>
        /// <param name="logger">The (injected) <see cref="ILogger{ArchiveFilePreviewService}" /> logger.</param>
        public ArchiveFilePreviewService(ILogger<ArchiveFilePreviewService> logger)
        {
            this.logger = logger;
        }

        /// <summary>
        /// Finds the default displayable file node in the archive tree, preferring well-known manifest or readme files.
        /// </summary>
        /// <param name="nodes">The root archive tree nodes.</param>
        /// <returns>The selected <see cref="ArchiveTreeNode" />, or <see langword="null" /> if no displayable file exists.</returns>
        public ArchiveTreeNode FindDefaultDisplayableFile(IReadOnlyList<ArchiveTreeNode> nodes)
        {
            if (nodes == null || nodes.Count == 0)
            {
                return null;
            }

            List<ArchiveTreeNode> flattenedFiles = [];
            CollectFiles(nodes, flattenedFiles);
            var depthOrderedFiles = flattenedFiles.OrderBy(file => file.FullPath.Count(character => character == '/')).ToList();

            foreach (var preferredName in PreferredDefaultFileNames)
            {
                var preferredMatch = depthOrderedFiles.FirstOrDefault(file => string.Equals(file.Name, preferredName, StringComparison.OrdinalIgnoreCase) && ClassifyFile(file.FullPath) != ArchiveFilePreviewKind.Unsupported);

                if (preferredMatch != null)
                {
                    return preferredMatch;
                }
            }

            return depthOrderedFiles.FirstOrDefault(file => ClassifyFile(file.FullPath) != ArchiveFilePreviewKind.Unsupported);
        }

        /// <summary>
        /// Asynchronously reads and formats the preview content for a specific file inside a spooled archive.
        /// </summary>
        /// <param name="archiveFilePath">The path to the spooled archive file.</param>
        /// <param name="entryPath">The relative path of the entry inside the archive.</param>
        /// <param name="maxPreviewBytes">The maximum number of bytes allowed for inline preview.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{ArchiveFilePreviewModel}" /> containing the prepared preview model.</returns>
        public async Task<ErrorOr<ArchiveFilePreviewModel>> ReadFilePreviewAsync(string archiveFilePath, string entryPath, long maxPreviewBytes, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(archiveFilePath) || !File.Exists(archiveFilePath))
            {
                return Error.NotFound(description: "Spooled archive file could not be found.");
            }

            var normalizedTarget = entryPath.NormalizeArchiveEntryPath();

            if (string.IsNullOrWhiteSpace(normalizedTarget))
            {
                return Error.NotFound(description: $"Entry '{entryPath}' was not found in the archive.");
            }

            try
            {
                await using var archive = await ZipFile.OpenReadAsync(archiveFilePath, token);
                var entry = archive.FindArchiveEntry(normalizedTarget);

                if (entry == null)
                {
                    return Error.NotFound(description: $"Entry '{normalizedTarget}' was not found in the archive.");
                }

                var fileName = Path.GetFileName(normalizedTarget);
                var previewKind = ClassifyFile(normalizedTarget);

                if (previewKind == ArchiveFilePreviewKind.Unsupported)
                {
                    return CreateUnsupportedPreview(fileName, normalizedTarget, entry.Length, "This file type cannot be previewed inline. Open Raw to view or download it.");
                }

                if (entry.Length > maxPreviewBytes)
                {
                    return CreateUnsupportedPreview(fileName, normalizedTarget, entry.Length, "This file exceeds the inline preview size limit. Open Raw to view or download it.");
                }

                if (previewKind == ArchiveFilePreviewKind.Image)
                {
                    return CreateImagePreview(fileName, normalizedTarget, entry.Length);
                }

                var buffer = await ReadEntryBytesAsync(entry, maxPreviewBytes, token);

                if (buffer == null)
                {
                    return CreateUnsupportedPreview(fileName, normalizedTarget, entry.Length, "This file exceeds the inline preview size limit. Open Raw to view or download it.");
                }

                using var stream = new MemoryStream(buffer, false);
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                var text = await reader.ReadToEndAsync(token);

                return previewKind == ArchiveFilePreviewKind.Markdown
                    ? CreateMarkdownPreview(fileName, normalizedTarget, buffer.LongLength, text)
                    : CreateTextOrJsonPreview(fileName, normalizedTarget, buffer.LongLength, previewKind, text);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Failed to read preview for entry {EntryPath} in archive {ArchiveFilePath}.", normalizedTarget, archiveFilePath);
                return Error.Failure(description: "Unable to load the selected file preview.");
            }
        }

        /// <summary>
        /// Resolves the HTTP content type for serving an archive entry as a raw response.
        /// </summary>
        /// <param name="entryPath">The relative archive entry path.</param>
        /// <returns>The MIME content type string.</returns>
        public string ResolveRawContentType(string entryPath)
        {
            if (string.IsNullOrWhiteSpace(entryPath))
            {
                return "application/octet-stream";
            }

            var extension = Path.GetExtension(entryPath);

            if (ImageMimeTypes.TryGetValue(extension, out var contentType))
            {
                return contentType;
            }

            var previewKind = ClassifyFile(entryPath);

            return previewKind is ArchiveFilePreviewKind.Text or ArchiveFilePreviewKind.Json or ArchiveFilePreviewKind.Markdown
                ? "text/plain; charset=utf-8"
                : "application/octet-stream";
        }

        /// <summary>
        /// Classifies an archive entry path into its display preview kind.
        /// </summary>
        /// <param name="entryPath">The relative archive entry path.</param>
        /// <returns>The resolved <see cref="ArchiveFilePreviewKind" /> value.</returns>
        private static ArchiveFilePreviewKind ClassifyFile(string entryPath)
        {
            if (string.IsNullOrWhiteSpace(entryPath))
            {
                return ArchiveFilePreviewKind.Unsupported;
            }

            var fileName = Path.GetFileName(entryPath);
            var extension = Path.GetExtension(fileName);

            foreach (var (previewKind, extensions) in ExtensionPreviewKinds)
            {
                if (extensions.Contains(extension))
                {
                    return previewKind;
                }
            }

            return KnownTextFileNames.Contains(fileName)
                ? ArchiveFilePreviewKind.Text
                : ArchiveFilePreviewKind.Unsupported;
        }

        /// <summary>
        /// Recursively collects all file nodes from the archive tree in display order.
        /// </summary>
        /// <param name="nodes">The nodes to traverse.</param>
        /// <param name="collector">The destination list for file nodes.</param>
        private static void CollectFiles(IReadOnlyList<ArchiveTreeNode> nodes, List<ArchiveTreeNode> collector)
        {
            foreach (var node in nodes)
            {
                if (node.IsDirectory)
                {
                    CollectFiles(node.Children, collector);
                }
                else
                {
                    collector.Add(node);
                }
            }
        }

        /// <summary>
        /// Creates an <see cref="ArchiveFilePreviewModel" /> for an image preview served via the raw HTTP endpoint.
        /// </summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="fullPath">The normalized entry path.</param>
        /// <param name="sizeInBytes">The uncompressed file size in bytes.</param>
        /// <returns>The constructed <see cref="ArchiveFilePreviewModel" />.</returns>
        private static ArchiveFilePreviewModel CreateImagePreview(string fileName, string fullPath, long sizeInBytes)
        {
            return new ArchiveFilePreviewModel
            {
                FileName = fileName,
                FullPath = fullPath,
                SizeInBytes = sizeInBytes,
                PreviewKind = ArchiveFilePreviewKind.Image
            };
        }

        /// <summary>
        /// Creates an <see cref="ArchiveFilePreviewModel" /> for a rendered Markdown document preview.
        /// </summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="fullPath">The normalized entry path.</param>
        /// <param name="sizeInBytes">The uncompressed file size in bytes.</param>
        /// <param name="text">The decoded Markdown source text.</param>
        /// <returns>The constructed <see cref="ArchiveFilePreviewModel" />.</returns>
        private static ArchiveFilePreviewModel CreateMarkdownPreview(string fileName, string fullPath, long sizeInBytes, string text)
        {
            // After ticket #232, remove the Markdig usage and replace with the <ForgeMarkdown> component.
            var renderedHtml = new HtmlSanitizer().Sanitize(Markdown.ToHtml(text, SafeMarkdownPipeline));

            return new ArchiveFilePreviewModel
            {
                FileName = fileName,
                FullPath = fullPath,
                SizeInBytes = sizeInBytes,
                PreviewKind = ArchiveFilePreviewKind.Markdown,
                RenderedHtml = renderedHtml
            };
        }

        /// <summary>
        /// Creates an <see cref="ArchiveFilePreviewModel" /> for plain text or formatted JSON content.
        /// </summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="fullPath">The normalized entry path.</param>
        /// <param name="sizeInBytes">The uncompressed file size in bytes.</param>
        /// <param name="previewKind">
        /// The resolved preview kind (<see cref="ArchiveFilePreviewKind.Text" /> or
        /// <see cref="ArchiveFilePreviewKind.Json" />).
        /// </param>
        /// <param name="text">The decoded text content.</param>
        /// <returns>The constructed <see cref="ArchiveFilePreviewModel" />.</returns>
        private static ArchiveFilePreviewModel CreateTextOrJsonPreview(string fileName, string fullPath, long sizeInBytes, ArchiveFilePreviewKind previewKind, string text)
        {
            var formattedText = previewKind == ArchiveFilePreviewKind.Json ? TryFormatJson(text) : text;

            return new ArchiveFilePreviewModel
            {
                FileName = fileName,
                FullPath = fullPath,
                SizeInBytes = sizeInBytes,
                PreviewKind = previewKind,
                Lines = SplitLines(formattedText)
            };
        }

        /// <summary>
        /// Asynchronously reads bytes from the given <see cref="ZipArchiveEntry" /> while enforcing
        /// <paramref name="maxPreviewBytes" />.
        /// </summary>
        /// <param name="entry">The zip archive entry to read.</param>
        /// <param name="maxPreviewBytes">The maximum number of bytes allowed to decompress.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// A byte array containing the entry bytes, or <see langword="null" /> if the uncompressed stream exceeds
        /// <paramref name="maxPreviewBytes" />.
        /// </returns>
        private static async Task<byte[]> ReadEntryBytesAsync(ZipArchiveEntry entry, long maxPreviewBytes, CancellationToken token)
        {
            // Enforce maxPreviewBytes while streaming rather than trusting entry.Length to prevent zip bombs.
            var effectiveMaxBytes = Math.Max(maxPreviewBytes, 0);
            var clampedCapacity = (int)Math.Clamp(entry.Length, 0, Math.Min(effectiveMaxBytes, MaxInitialMemoryStreamCapacity));
            await using var entryStream = await entry.OpenAsync(token);

            using var memoryStream = new MemoryStream(clampedCapacity);
            var buffer = new byte[EntryReadBufferSize];
            long totalBytesRead = 0;

            while (true)
            {
                var remainingAllowed = effectiveMaxBytes - totalBytesRead;
                var bytesToRead = remainingAllowed >= buffer.Length ? buffer.Length : (int)remainingAllowed + 1;
                var bytesRead = await entryStream.ReadAsync(buffer.AsMemory(0, bytesToRead), token);

                if (bytesRead == 0)
                {
                    break;
                }

                totalBytesRead += bytesRead;

                if (totalBytesRead > effectiveMaxBytes)
                {
                    return null;
                }

                memoryStream.Write(buffer, 0, bytesRead);
            }

            return memoryStream.ToArray();
        }

        /// <summary>
        /// Attempts to pretty-print a JSON payload, returning the original text if parsing fails.
        /// </summary>
        /// <param name="rawJson">The raw JSON text.</param>
        /// <returns>The indented JSON string or the original text.</returns>
        private static string TryFormatJson(string rawJson)
        {
            try
            {
                using var document = JsonDocument.Parse(rawJson);
                return JsonSerializer.Serialize(document.RootElement, IndentedJsonOptions);
            }
            catch (JsonException)
            {
                return rawJson;
            }
        }

        /// <summary>
        /// Splits a text payload into individual lines for virtualized rendering.
        /// </summary>
        /// <param name="text">The text content to split.</param>
        /// <returns>A list of individual lines.</returns>
        private static List<string> SplitLines(string text)
        {
            List<string> lines = [];
            using var reader = new StringReader(text);

            while (reader.ReadLine() is { } line)
            {
                lines.Add(line);
            }

            if (lines.Count == 0)
            {
                lines.Add(string.Empty);
            }

            return lines;
        }

        /// <summary>
        /// Creates an <see cref="ArchiveFilePreviewModel" /> representing an unsupported or binary file.
        /// </summary>
        /// <param name="fileName">The file name.</param>
        /// <param name="fullPath">The normalized entry path.</param>
        /// <param name="sizeInBytes">The uncompressed file size in bytes.</param>
        /// <param name="reason">The explanation displayed to the user.</param>
        /// <returns>The constructed <see cref="ArchiveFilePreviewModel" />.</returns>
        private static ArchiveFilePreviewModel CreateUnsupportedPreview(string fileName, string fullPath, long sizeInBytes, string reason)
        {
            return new ArchiveFilePreviewModel
            {
                FileName = fileName,
                FullPath = fullPath,
                SizeInBytes = sizeInBytes,
                PreviewKind = ArchiveFilePreviewKind.Unsupported,
                UnsupportedReason = reason
            };
        }
    }
}
