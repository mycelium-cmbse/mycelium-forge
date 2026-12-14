// ------------------------------------------------------------------------------------------------
// <copyright file="IArchiveFilePreviewService.cs" company="Starion Group S.A.">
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
    /// Defines operations for selecting, loading, formatting, and resolving content types for archive file previews.
    /// </summary>
    public interface IArchiveFilePreviewService
    {
        /// <summary>
        /// Finds the default displayable file node in the archive tree, preferring well-known manifest or readme files.
        /// </summary>
        /// <param name="nodes">The root archive tree nodes.</param>
        /// <returns>The selected <see cref="ArchiveTreeNode" />, or <see langword="null" /> if no displayable file exists.</returns>
        ArchiveTreeNode FindDefaultDisplayableFile(IReadOnlyList<ArchiveTreeNode> nodes);

        /// <summary>
        /// Asynchronously reads and formats the preview content for a specific file inside a spooled archive.
        /// </summary>
        /// <param name="archiveFilePath">The path to the spooled archive file.</param>
        /// <param name="entryPath">The relative path of the entry inside the archive.</param>
        /// <param name="maxPreviewBytes">The maximum number of bytes allowed for inline preview.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>An <see cref="ErrorOr{ArchiveFilePreviewModel}" /> containing the prepared preview model.</returns>
        Task<ErrorOr<ArchiveFilePreviewModel>> ReadFilePreviewAsync(string archiveFilePath, string entryPath, long maxPreviewBytes, CancellationToken token = default);

        /// <summary>
        /// Resolves the HTTP content type for serving an archive entry as a raw response.
        /// </summary>
        /// <param name="entryPath">The relative archive entry path.</param>
        /// <returns>The MIME content type string.</returns>
        string ResolveRawContentType(string entryPath);
    }
}
