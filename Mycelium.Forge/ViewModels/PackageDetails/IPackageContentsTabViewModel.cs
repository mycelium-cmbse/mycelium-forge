// ------------------------------------------------------------------------------------------------
// <copyright file="IPackageContentsTabViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.PackageDetails
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Defines the view model contract for the interactive package archive browser tab.
    /// </summary>
    public interface IPackageContentsTabViewModel : IDisposable
    {
        /// <summary>
        /// Gets the package DTO.
        /// </summary>
        IPackage Package { get; }

        /// <summary>
        /// Gets the owning scope DTO.
        /// </summary>
        IScope Owner { get; }

        /// <summary>
        /// Gets the selected package version DTO.
        /// </summary>
        IPackageVersion PackageVersion { get; }

        /// <summary>
        /// Gets a value indicating whether the archive hierarchy or a selected file preview is currently loading.
        /// </summary>
        bool IsLoading { get; }

        /// <summary>
        /// Gets a value indicating whether the archive exceeds the configured preview size threshold.
        /// </summary>
        bool IsTooLarge { get; }

        /// <summary>
        /// Gets the error message when archive loading fails, or an empty string when no error occurred.
        /// </summary>
        string ErrorMessage { get; }

        /// <summary>
        /// Gets the configured maximum archive size in bytes permitted for inline preview.
        /// </summary>
        long MaximumPreviewSize { get; }

        /// <summary>
        /// Gets the root folder and file nodes parsed from the package archive.
        /// </summary>
        IReadOnlyList<ArchiveTreeNode> TreeNodes { get; }

        /// <summary>
        /// Gets the total number of files contained inside the archive.
        /// </summary>
        int TotalFileCount { get; }

        /// <summary>
        /// Gets the archive file size in bytes.
        /// </summary>
        long ArchiveSizeInBytes { get; }

        /// <summary>
        /// Gets or sets the currently selected archive file node.
        /// </summary>
        ArchiveTreeNode SelectedNode { get; set; }

        /// <summary>
        /// Gets the prepared preview model for the currently selected file.
        /// </summary>
        ArchiveFilePreviewModel SelectedFilePreview { get; }

        /// <summary>
        /// Asynchronously initializes the archive browser state for the specified package version.
        /// </summary>
        /// <param name="package">The package DTO.</param>
        /// <param name="owner">The owning scope DTO.</param>
        /// <param name="packageVersion">The selected package version DTO.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        Task InitializeAsync(IPackage package, IScope owner, IPackageVersion packageVersion, CancellationToken token = default);
    }
}
