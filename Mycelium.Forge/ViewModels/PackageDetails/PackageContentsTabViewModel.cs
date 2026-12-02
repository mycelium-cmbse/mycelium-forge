// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTabViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.PackageDetails
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.Services;

    using ReactiveUI;

    /// <summary>
    /// Provides view model state and archive inspection logic for
    /// <see cref="Components.Pages.PackageDetails.Tabs.Contents.PackageContentsTab" />.
    /// </summary>
    public class PackageContentsTabViewModel : DisposableViewModel, IPackageContentsTabViewModel
    {
        /// <summary>
        /// The (injected) <see cref="ILogger{PackageContentsTabViewModel}" /> used for diagnostic logging.
        /// </summary>
        private readonly ILogger<PackageContentsTabViewModel> logger;

        /// <summary>
        /// The (injected) <see cref="IPackageArchiveService" /> used to spool and inspect archives.
        /// </summary>
        private readonly IPackageArchiveService packageArchiveService;

        /// <summary>
        /// The (injected) <see cref="IArchiveFilePreviewService" /> used to resolve default files and load previews.
        /// </summary>
        private readonly IArchiveFilePreviewService archiveFilePreviewService;

        /// <summary>
        /// The file path to the temporary spooled archive on local disk.
        /// </summary>
        private string spooledArchivePath = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="PackageContentsTabViewModel" /> class.
        /// </summary>
        /// <param name="packageArchiveService">The (injected) <see cref="IPackageArchiveService" />.</param>
        /// <param name="archiveFilePreviewService">The (injected) <see cref="IArchiveFilePreviewService" />.</param>
        /// <param name="configuration">The (injected) <see cref="IConfiguration" />.</param>
        /// <param name="logger">The (injected) <see cref="ILogger{PackageContentsTabViewModel}" />.</param>
        public PackageContentsTabViewModel(IPackageArchiveService packageArchiveService, IArchiveFilePreviewService archiveFilePreviewService, IConfiguration configuration, ILogger<PackageContentsTabViewModel> logger)
        {
            this.packageArchiveService = packageArchiveService;
            this.archiveFilePreviewService = archiveFilePreviewService;
            this.logger = logger;

            var configuredLimitMb = configuration.GetValue<int?>(ConfigurationConstants.MaximumArchivePreviewSizeInMb);
            var limitMb = configuredLimitMb is > 0 ? configuredLimitMb.Value : ConfigurationConstants.DefaultMaximumArchivePreviewSizeInMb;
            this.MaximumPreviewSize = (long)limitMb * 1024 * 1024;

            this.Disposables.Add(this.WhenAnyValue(x => x.SelectedNode).SubscribeAsync(this.LoadFilePreviewAsync));
        }

        /// <summary>
        /// Gets the package DTO.
        /// </summary>
        public IPackage Package { get; private set; }

        /// <summary>
        /// Gets the owning scope DTO.
        /// </summary>
        public IScope Owner { get; private set; }

        /// <summary>
        /// Gets the selected package version DTO.
        /// </summary>
        public IPackageVersion PackageVersion { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the archive hierarchy or a selected file preview is currently loading.
        /// </summary>
        public bool IsLoading
        {
            get;
            private set => this.RaiseAndSetIfChanged(ref field, value);
        }

        /// <summary>
        /// Gets a value indicating whether the archive exceeds the configured preview size threshold.
        /// </summary>
        public bool IsTooLarge { get; private set; }

        /// <summary>
        /// Gets the error message when archive loading fails, or an empty string when no error occurred.
        /// </summary>
        public string ErrorMessage { get; private set; } = string.Empty;

        /// <summary>
        /// Gets the configured maximum archive size in bytes permitted for inline preview.
        /// </summary>
        public long MaximumPreviewSize { get; }

        /// <summary>
        /// Gets the root folder and file nodes parsed from the package archive.
        /// </summary>
        public IReadOnlyList<ArchiveTreeNode> TreeNodes { get; private set; } = [];

        /// <summary>
        /// Gets the total number of files contained inside the archive.
        /// </summary>
        public int TotalFileCount { get; private set; }

        /// <summary>
        /// Gets the archive file size in bytes.
        /// </summary>
        public long ArchiveSizeInBytes { get; private set; }

        /// <summary>
        /// Gets or sets the currently selected archive file node.
        /// </summary>
        public ArchiveTreeNode SelectedNode
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        /// <summary>
        /// Gets the prepared preview model for the currently selected file.
        /// </summary>
        public ArchiveFilePreviewModel SelectedFilePreview
        {
            get;
            private set => this.RaiseAndSetIfChanged(ref field, value);
        }

        /// <summary>
        /// Asynchronously initializes the archive browser state for the specified package version.
        /// </summary>
        /// <param name="package">The package DTO.</param>
        /// <param name="owner">The owning scope DTO.</param>
        /// <param name="packageVersion">The selected package version DTO.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        public async Task InitializeAsync(IPackage package, IScope owner, IPackageVersion packageVersion, CancellationToken token = default)
        {
            if (package == null || owner == null || packageVersion == null)
            {
                return;
            }

            this.Package = package;
            this.Owner = owner;
            this.PackageVersion = packageVersion;
            this.ArchiveSizeInBytes = packageVersion.SizeInBytes;

            if (packageVersion.SizeInBytes > this.MaximumPreviewSize)
            {
                this.IsTooLarge = true;
                return;
            }

            await this.LoadArchiveAsync(package, owner, packageVersion, token);
        }

        /// <summary>
        /// Releases unmanaged and optionally managed resources and cleans up any spooled temporary archive file.
        /// </summary>
        /// <param name="disposing">
        /// <see langword="true" /> to release both managed and unmanaged resources; <see langword="false" /> to release only
        /// unmanaged resources.
        /// </param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.packageArchiveService.CleanupTempFile(this.spooledArchivePath);
                this.spooledArchivePath = string.Empty;
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// Spools the archive to a temporary file, parses its tree hierarchy, and selects the default displayable file.
        /// </summary>
        /// <param name="package">The package DTO.</param>
        /// <param name="owner">The owning scope DTO.</param>
        /// <param name="packageVersion">The selected package version DTO.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous archive load.</returns>
        private async Task LoadArchiveAsync(IPackage package, IScope owner, IPackageVersion packageVersion, CancellationToken token)
        {
            this.IsLoading = true;

            try
            {
                var spoolResult = await this.packageArchiveService.SpoolArchiveToTempFileAsync(packageVersion.CheckSum, token);

                if (spoolResult.IsError)
                {
                    this.ErrorMessage = spoolResult.FirstError.Description;
                    return;
                }

                this.spooledArchivePath = spoolResult.Value;
                var treeResult = this.packageArchiveService.ReadArchiveTree(this.spooledArchivePath);

                if (treeResult.IsError)
                {
                    this.ErrorMessage = treeResult.FirstError.Description;
                    return;
                }

                this.TreeNodes = treeResult.Value.Nodes;
                this.TotalFileCount = treeResult.Value.TotalFileCount;
                this.SelectedNode = this.archiveFilePreviewService.FindDefaultDisplayableFile(this.TreeNodes);
            }
            catch (OperationCanceledException exception)
            {
                if (this.logger.IsEnabled(LogLevel.Debug))
                {
                    this.logger.LogDebug(exception, "Archive browser initialization cancelled for {Scope}/{Package} {Version}.", owner.ShortName, package.ShortName, packageVersion.GetVersion());
                }
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Failed to initialize package archive browser for {Scope}/{Package} {Version}.", owner.ShortName, package.ShortName, packageVersion.GetVersion());
                this.ErrorMessage = "Unable to load the package archive contents.";
            }
            finally
            {
                this.IsLoading = false;
            }
        }

        /// <summary>
        /// Loads the preview model for the given file node.
        /// </summary>
        /// <param name="fileNode">The selected file <see cref="ArchiveTreeNode" />.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous preview load.</returns>
        private async Task LoadFilePreviewAsync(ArchiveTreeNode fileNode)
        {
            if (fileNode == null || fileNode.IsDirectory || string.IsNullOrWhiteSpace(this.spooledArchivePath))
            {
                return;
            }

            this.IsLoading = true;

            try
            {
                var previewResult = await this.archiveFilePreviewService.ReadFilePreviewAsync(this.spooledArchivePath, fileNode.FullPath, ConfigurationConstants.MaximumFilePreviewSizeInBytes);

                if (this.SelectedNode != fileNode)
                {
                    return;
                }

                if (previewResult.IsError)
                {
                    this.SelectedFilePreview = new ArchiveFilePreviewModel
                    {
                        FileName = fileNode.Name,
                        FullPath = fileNode.FullPath,
                        SizeInBytes = fileNode.SizeInBytes,
                        PreviewKind = ArchiveFilePreviewKind.Unsupported,
                        UnsupportedReason = previewResult.FirstError.Description
                    };

                    return;
                }

                this.SelectedFilePreview = previewResult.Value;
            }
            catch (OperationCanceledException exception)
            {
                if (this.logger.IsEnabled(LogLevel.Debug))
                {
                    this.logger.LogDebug(exception, "File preview load cancelled for entry {EntryPath}.", fileNode.FullPath);
                }
            }
            catch (Exception exception)
            {
                this.logger.LogError(exception, "Failed to load file preview for entry {EntryPath}.", fileNode.FullPath);
            }
            finally
            {
                this.IsLoading = false;
            }
        }
    }
}
