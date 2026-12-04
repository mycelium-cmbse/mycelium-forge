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
    using System.Reactive.Linq;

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
        /// The maximum individual file size in bytes allowed for inline preview rendering.
        /// </summary>
        private const long MaximumFilePreviewSizeInBytes = 5 * 1024 * 1024;

        /// <summary>
        /// The (injected) <see cref="IArchiveFilePreviewService" /> used to resolve default files and load previews.
        /// </summary>
        private readonly IArchiveFilePreviewService archiveFilePreviewService;

        /// <summary>
        /// The cancellation token linked to <see cref="disposalTokenSource" />.
        /// </summary>
        /// <remarks>
        /// Cancels in-flight archive spooling or file reads when navigating away or switching tabs mid-load so the
        /// temporary spooled file is cleaned up cleanly. Cached as a value-type token so <see cref="CancellationToken.IsCancellationRequested" />
        /// remains safe to query after <see cref="disposalTokenSource" /> is disposed.
        /// </remarks>
        private readonly CancellationToken disposalToken;

        /// <summary>
        /// The cancellation token source cancelled when this view model is disposed.
        /// </summary>
        private readonly CancellationTokenSource disposalTokenSource = new();

        /// <summary>
        /// The (injected) <see cref="ILogger{PackageContentsTabViewModel}" /> used for diagnostic logging.
        /// </summary>
        private readonly ILogger<PackageContentsTabViewModel> logger;

        /// <summary>
        /// The (injected) <see cref="INotificationService" /> used to surface preview loading failures.
        /// </summary>
        private readonly INotificationService notificationService;

        /// <summary>
        /// The (injected) <see cref="IPackageArchiveService" /> used to spool and inspect archives.
        /// </summary>
        private readonly IPackageArchiveService packageArchiveService;

        /// <summary>
        /// The file path to the temporary spooled archive on local disk.
        /// </summary>
        private string spooledArchivePath = string.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="PackageContentsTabViewModel" /> class.
        /// </summary>
        /// <param name="packageArchiveService">The (injected) <see cref="IPackageArchiveService" />.</param>
        /// <param name="archiveFilePreviewService">The (injected) <see cref="IArchiveFilePreviewService" />.</param>
        /// <param name="notificationService">The (injected) <see cref="INotificationService" />.</param>
        /// <param name="configuration">The (injected) <see cref="IConfiguration" />.</param>
        /// <param name="logger">The (injected) <see cref="ILogger{PackageContentsTabViewModel}" />.</param>
        public PackageContentsTabViewModel(IPackageArchiveService packageArchiveService, IArchiveFilePreviewService archiveFilePreviewService, INotificationService notificationService, IConfiguration configuration, ILogger<PackageContentsTabViewModel> logger)
        {
            this.packageArchiveService = packageArchiveService;
            this.archiveFilePreviewService = archiveFilePreviewService;
            this.notificationService = notificationService;
            this.logger = logger;
            this.disposalToken = this.disposalTokenSource.Token;

            var configuredLimitMb = configuration.GetValue<int?>(ConfigurationConstants.MaximumArchivePreviewSizeInMb);
            var limitMb = configuredLimitMb is > 0 ? configuredLimitMb.Value : ConfigurationConstants.DefaultMaximumArchivePreviewSizeInMb;
            this.MaximumPreviewSize = (long)limitMb * 1024 * 1024;

            this.Disposables.Add(this.WhenAnyValue(x => x.SelectedNode).Select(node => Observable.FromAsync(previewToken => this.LoadFilePreviewAsync(node, previewToken))).Switch().Subscribe());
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
        public bool IsTooLarge
        {
            get;
            private set => this.RaiseAndSetIfChanged(ref field, value);
        }

        /// <summary>
        /// Gets the error message when archive loading fails, or an empty string when no error occurred.
        /// </summary>
        public string ErrorMessage
        {
            get;
            private set => this.RaiseAndSetIfChanged(ref field, value);
        } = string.Empty;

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
            if (this.disposalToken.IsCancellationRequested || package == null || owner == null || packageVersion == null)
            {
                return;
            }

            this.Package = package;
            this.Owner = owner;
            this.PackageVersion = packageVersion;

            if (packageVersion.SizeInBytes > this.MaximumPreviewSize)
            {
                this.IsTooLarge = true;
                return;
            }

            using var linkedTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token, this.disposalToken);
            await this.LoadArchiveAsync(package, owner, packageVersion, linkedTokenSource.Token);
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
            if (!disposing || this.disposalToken.IsCancellationRequested)
            {
                return;
            }

            this.disposalTokenSource.Cancel();
            base.Dispose(true);
            this.packageArchiveService.CleanupTempFile(this.spooledArchivePath);
            this.spooledArchivePath = string.Empty;
            this.disposalTokenSource.Dispose();
        }

        /// <summary>
        /// Spools the archive to a temporary file, parses its tree hierarchy, and loads the default displayable file preview.
        /// </summary>
        /// <param name="package">The package DTO.</param>
        /// <param name="owner">The owning scope DTO.</param>
        /// <param name="packageVersion">The selected package version DTO.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous archive load.</returns>
        private async Task LoadArchiveAsync(IPackage package, IScope owner, IPackageVersion packageVersion, CancellationToken token)
        {
            this.IsLoading = true;
            var archivePath = string.Empty;

            try
            {
                var spoolResult = await this.packageArchiveService.SpoolArchiveToTempFileAsync(packageVersion.CheckSum, token);

                if (spoolResult.IsError)
                {
                    token.ThrowIfCancellationRequested();
                    this.ErrorMessage = spoolResult.FirstError.Description;
                    return;
                }

                if (token.IsCancellationRequested)
                {
                    this.packageArchiveService.CleanupTempFile(spoolResult.Value);
                    token.ThrowIfCancellationRequested();
                }

                this.spooledArchivePath = spoolResult.Value;
                archivePath = this.spooledArchivePath;
                var treeResult = await this.packageArchiveService.ReadArchiveTreeAsync(archivePath, token);
                token.ThrowIfCancellationRequested();

                if (treeResult.IsError)
                {
                    this.ErrorMessage = treeResult.FirstError.Description;
                    return;
                }

                this.TreeNodes = treeResult.Value.Nodes;
                this.TotalFileCount = treeResult.Value.TotalFileCount;
                var defaultFileNode = this.archiveFilePreviewService.FindDefaultDisplayableFile(this.TreeNodes);

                if (defaultFileNode != null)
                {
                    await this.ReadAndApplyPreviewAsync(defaultFileNode, token);
                    token.ThrowIfCancellationRequested();

                    if (this.SelectedFilePreview != null)
                    {
                        this.SelectedNode = defaultFileNode;
                    }
                }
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

                if (!token.IsCancellationRequested)
                {
                    this.ErrorMessage = "Unable to load the package archive contents.";
                }
            }
            finally
            {
                if (this.disposalToken.IsCancellationRequested)
                {
                    this.packageArchiveService.CleanupTempFile(archivePath);
                }
                else
                {
                    this.IsLoading = false;
                }
            }
        }

        /// <summary>
        /// Loads the preview model for the given file node while cancelling any superseded preview request.
        /// </summary>
        /// <param name="fileNode">The selected file <see cref="ArchiveTreeNode" />.</param>
        /// <param name="token">The cancellation token triggered when selection changes.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous preview load.</returns>
        private async Task LoadFilePreviewAsync(ArchiveTreeNode fileNode, CancellationToken token)
        {
            if (this.disposalToken.IsCancellationRequested || string.IsNullOrWhiteSpace(this.spooledArchivePath))
            {
                return;
            }

            if (fileNode == null || fileNode.IsDirectory)
            {
                if (this.TreeNodes.Count > 0)
                {
                    this.IsLoading = false;
                }

                return;
            }

            if (string.Equals(this.SelectedFilePreview?.FullPath, fileNode.FullPath, StringComparison.Ordinal))
            {
                this.IsLoading = false;
                return;
            }

            this.IsLoading = true;
            using var linkedTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token, this.disposalToken);

            try
            {
                await this.ReadAndApplyPreviewAsync(fileNode, linkedTokenSource.Token);
            }
            finally
            {
                if (!token.IsCancellationRequested && this.SelectedNode == fileNode)
                {
                    this.IsLoading = false;
                }
            }
        }

        /// <summary>
        /// Reads the preview for <paramref name="fileNode" /> from the spooled archive and applies it to
        /// <see cref="SelectedFilePreview" />.
        /// </summary>
        /// <param name="fileNode">The archive file node to preview.</param>
        /// <param name="token">The cancellation token already linked to <see cref="disposalToken" />.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous preview read.</returns>
        private async Task ReadAndApplyPreviewAsync(ArchiveTreeNode fileNode, CancellationToken token)
        {
            var archivePath = this.spooledArchivePath;

            try
            {
                var previewResult = await this.archiveFilePreviewService.ReadFilePreviewAsync(archivePath, fileNode.FullPath, MaximumFilePreviewSizeInBytes, token);
                token.ThrowIfCancellationRequested();

                if (previewResult.IsError)
                {
                    this.SelectedFilePreview = null;
                    this.notificationService.AddNotification(previewResult.FirstError.Description, "Error", NotificationType.Error);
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

                if (!token.IsCancellationRequested)
                {
                    this.SelectedFilePreview = null;
                    this.notificationService.AddNotification("Unable to load the selected file preview.", "Error", NotificationType.Error);
                }
            }
            finally
            {
                if (this.disposalToken.IsCancellationRequested)
                {
                    this.packageArchiveService.CleanupTempFile(archivePath);
                }
            }
        }
    }
}
