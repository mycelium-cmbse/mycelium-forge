// ------------------------------------------------------------------------------------------------
// <copyright file="IPackageArchiveService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    using ErrorOr;

    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Defines operations for spooling package archives to disk and reading their entry hierarchy.
    /// </summary>
    public interface IPackageArchiveService
    {
        /// <summary>
        /// Asynchronously spools an archive artifact from object storage to a temporary file on disk.
        /// </summary>
        /// <param name="contentHash">The SHA-256 content hash of the archive artifact.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{String}" /> containing the temporary file path on success.</returns>
        Task<ErrorOr<string>> SpoolArchiveToTempFileAsync(string contentHash, CancellationToken token = default);

        /// <summary>
        /// Deletes a previously spooled temporary archive file from disk if it exists.
        /// </summary>
        /// <param name="filePath">The path to the temporary archive file.</param>
        void CleanupTempFile(string filePath);

        /// <summary>
        /// Asynchronously reads the folder and file hierarchy from a spooled package archive on disk.
        /// </summary>
        /// <param name="archiveFilePath">The path to the spooled archive file.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// An <see cref="ErrorOr{T}" /> containing the root tree nodes and total file count.
        /// </returns>
        Task<ErrorOr<(IReadOnlyList<ArchiveTreeNode> Nodes, int TotalFileCount)>> ReadArchiveTreeAsync(string archiveFilePath, CancellationToken token = default);
    }
}
