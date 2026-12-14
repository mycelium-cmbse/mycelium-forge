// ------------------------------------------------------------------------------------------------
// <copyright file="PackageArchiveService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using System.IO.Compression;

    using ErrorOr;

    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.Storage.Stores;

    /// <summary>
    /// Provides operations for spooling package archives to disk and reading their entry hierarchy.
    /// </summary>
    public class PackageArchiveService : IPackageArchiveService
    {
        /// <summary>
        /// The temporary subdirectory name used for spooled archive preview files.
        /// </summary>
        public const string CacheDirectoryName = "mycelium_forge_archive_previews";

        /// <summary>
        /// The buffer size in bytes used when spooling archive streams to temporary files.
        /// </summary>
        private const int BufferSize = 128 * 1024;

        /// <summary>
        /// The (injected) <see cref="IArtifactStore" /> used to retrieve archive blobs.
        /// </summary>
        private readonly IArtifactStore artifactStore;

        /// <summary>
        /// The directory used for temporary spooled archive preview files.
        /// </summary>
        private readonly string cacheDirectory;

        /// <summary>
        /// The (injected) <see cref="ILogger{PackageArchiveService}" /> used for diagnostic logging.
        /// </summary>
        private readonly ILogger<PackageArchiveService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="PackageArchiveService" /> class.
        /// </summary>
        /// <param name="artifactStore">The (injected) <see cref="IArtifactStore" /> object storage service.</param>
        /// <param name="logger">The (injected) <see cref="ILogger{PackageArchiveService}" /> logger.</param>
        public PackageArchiveService(IArtifactStore artifactStore, ILogger<PackageArchiveService> logger)
        {
            this.artifactStore = artifactStore;
            this.logger = logger;
            this.cacheDirectory = Path.Combine(Path.GetTempPath(), CacheDirectoryName);
        }

        /// <summary>
        /// Asynchronously spools an archive artifact from object storage to a temporary file on disk.
        /// </summary>
        /// <param name="contentHash">The SHA-256 content hash of the archive artifact.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{String}" /> containing the temporary file path on success.</returns>
        public async Task<ErrorOr<string>> SpoolArchiveToTempFileAsync(string contentHash, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(contentHash))
            {
                return Error.Validation(nameof(contentHash), "Artifact content hash is required.");
            }

            var artifactResult = await this.artifactStore.GetArtifactAsync(contentHash, token);

            if (artifactResult.IsError)
            {
                return artifactResult.Errors;
            }

            await using var sourceStream = artifactResult.Value;
            Directory.CreateDirectory(this.cacheDirectory);
            var tempFilePath = Path.Combine(this.cacheDirectory, $"{Guid.NewGuid():N}.archive");

            try
            {
                await using var fileStream = new FileStream(tempFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, FileOptions.Asynchronous);
                await sourceStream.CopyToAsync(fileStream, BufferSize, token);
                return tempFilePath;
            }
            catch (OperationCanceledException)
            {
                this.CleanupTempFile(tempFilePath);
                throw;
            }
            catch (Exception exception)
            {
                this.CleanupTempFile(tempFilePath);
                this.logger.LogError(exception, "Failed to spool archive artifact {ContentHash} to temporary file.", contentHash);
                return Error.Failure(description: "Failed to load package archive from storage.");
            }
        }

        /// <summary>
        /// Deletes a previously spooled temporary archive file from disk if it exists.
        /// </summary>
        /// <param name="filePath">The path to the temporary archive file.</param>
        public void CleanupTempFile(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch (Exception exception)
            {
                this.logger.LogWarning(exception, "Failed to clean up temporary archive file {FilePath}.", filePath);
            }
        }

        /// <summary>
        /// Asynchronously reads the folder and file hierarchy from a spooled package archive on disk.
        /// </summary>
        /// <param name="archiveFilePath">The path to the spooled archive file.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{T}" /> containing the root tree nodes and total file count.
        /// </returns>
        public async Task<ErrorOr<(IReadOnlyList<ArchiveTreeNode> Nodes, int TotalFileCount)>> ReadArchiveTreeAsync(string archiveFilePath, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(archiveFilePath) || !File.Exists(archiveFilePath))
            {
                return Error.NotFound(description: "Spooled archive file could not be found.");
            }

            try
            {
                await using var archive = await ZipFile.OpenReadAsync(archiveFilePath, token);
                List<ArchiveTreeNode> rootNodes = [];
                Dictionary<string, ArchiveTreeNode> directoryLookup = new(StringComparer.Ordinal);
                HashSet<string> seenPaths = new(StringComparer.Ordinal);
                var totalFileCount = 0;

                foreach (var entry in archive.Entries)
                {
                    token.ThrowIfCancellationRequested();

                    if (entry.FullName.IsArchiveDirectoryEntry())
                    {
                        continue;
                    }

                    var normalizedPath = entry.FullName.NormalizeArchiveEntryPath();

                    if (string.IsNullOrWhiteSpace(normalizedPath) || !seenPaths.Add(normalizedPath))
                    {
                        continue;
                    }

                    if (!AddFileEntryToTree(rootNodes, directoryLookup, normalizedPath, entry.Length))
                    {
                        continue;
                    }

                    totalFileCount++;
                }

                SortAndCountNodes(rootNodes);
                return (rootNodes, totalFileCount);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (InvalidDataException exception)
            {
                this.logger.LogWarning(exception, "Archive file {ArchiveFilePath} is not a valid zip/kpar archive.", archiveFilePath);
                return Error.Validation(description: "The package archive is corrupted or uses an unsupported archive format.");
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Failed to read archive tree from {ArchiveFilePath}.", archiveFilePath);
                return Error.Failure(description: "Unable to read the package archive contents.");
            }
        }

        /// <summary>
        /// Adds a normalized file entry and its ancestor directories into the archive tree hierarchy, skipping collisions with
        /// existing directories.
        /// </summary>
        /// <param name="rootNodes">The root node collection.</param>
        /// <param name="directoryLookup">The lookup dictionary mapping directory paths to their <see cref="ArchiveTreeNode" />.</param>
        /// <param name="normalizedPath">The validated, normalized relative file path.</param>
        /// <param name="sizeInBytes">The uncompressed file size in bytes.</param>
        /// <returns>
        /// <see langword="true" /> if the file entry was added; <see langword="false" /> if it collided with an existing
        /// directory or file.
        /// </returns>
        private static bool AddFileEntryToTree(List<ArchiveTreeNode> rootNodes, Dictionary<string, ArchiveTreeNode> directoryLookup, string normalizedPath, long sizeInBytes)
        {
            if (directoryLookup.ContainsKey(normalizedPath))
            {
                return false;
            }

            var segments = normalizedPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            
            if (!TryGetOrCreateDirectoryChain(rootNodes, directoryLookup, segments, out var parentChildren))
            {
                return false;
            }

            var fileName = segments[^1];

            parentChildren.Add(new ArchiveTreeNode
            {
                Name = fileName,
                FullPath = normalizedPath,
                IsDirectory = false,
                SizeInBytes = sizeInBytes
            });

            return true;
        }

        /// <summary>
        /// Ensures all ancestor directory nodes exist for the specified path segments and outputs the leaf directory's child list.
        /// </summary>
        /// <param name="rootNodes">The root node collection.</param>
        /// <param name="directoryLookup">The lookup dictionary mapping directory paths to their <see cref="ArchiveTreeNode" />.</param>
        /// <param name="segments">The path segments where the final segment is the file name.</param>
        /// <param name="parentChildren">
        /// When this method returns, contains the child collection of the immediate parent directory or
        /// <paramref name="rootNodes" /> for root-level files, or an empty list if an ancestor path collides with an existing file node.
        /// </param>
        /// <returns>
        /// <see langword="true" /> if the directory chain succeeded; <see langword="false" /> if an ancestor path collides with an
        /// existing file node.
        /// </returns>
        private static bool TryGetOrCreateDirectoryChain(List<ArchiveTreeNode> rootNodes, Dictionary<string, ArchiveTreeNode> directoryLookup, string[] segments, out List<ArchiveTreeNode> parentChildren)
        {
            var currentChildren = rootNodes;
            var currentPath = string.Empty;

            for (var index = 0; index < segments.Length - 1; index++)
            {
                var folderName = segments[index];
                currentPath = string.IsNullOrEmpty(currentPath) ? folderName : $"{currentPath}/{folderName}";

                if (!directoryLookup.TryGetValue(currentPath, out var directoryNode))
                {
                    if (currentChildren.Any(existingNode => !existingNode.IsDirectory && string.Equals(existingNode.FullPath, currentPath, StringComparison.Ordinal)))
                    {
                        parentChildren = [];
                        return false;
                    }

                    directoryNode = new ArchiveTreeNode
                    {
                        Name = folderName,
                        FullPath = currentPath,
                        IsDirectory = true
                    };

                    directoryLookup[currentPath] = directoryNode;
                    currentChildren.Add(directoryNode);
                }

                currentChildren = directoryNode.Children;
            }

            parentChildren = currentChildren;
            return true;
        }

        /// <summary>
        /// Recursively sorts tree nodes (directories first, then alphabetical) and computes directory file counts.
        /// </summary>
        /// <param name="nodes">The collection of sibling nodes to sort and summarize.</param>
        /// <returns>The total number of files contained under the supplied nodes.</returns>
        private static int SortAndCountNodes(List<ArchiveTreeNode> nodes)
        {
            var fileCount = 0;

            foreach (var node in nodes)
            {
                if (node.IsDirectory)
                {
                    node.FileCount = SortAndCountNodes(node.Children);
                    fileCount += node.FileCount;
                }
                else
                {
                    fileCount++;
                }
            }

            nodes.Sort(CompareArchiveNodes);
            return fileCount;
        }

        /// <summary>
        /// Compares two <see cref="ArchiveTreeNode" /> instances ordering directories before files and sorting alphabetically.
        /// </summary>
        /// <param name="left">The left node to compare.</param>
        /// <param name="right">The right node to compare.</param>
        /// <returns>A signed integer indicating the relative sort order.</returns>
        private static int CompareArchiveNodes(ArchiveTreeNode left, ArchiveTreeNode right)
        {
            if (left.IsDirectory != right.IsDirectory)
            {
                return left.IsDirectory ? -1 : 1;
            }

            return StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        }
    }
}
