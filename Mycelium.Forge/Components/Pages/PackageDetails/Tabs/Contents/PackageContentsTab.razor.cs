// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTab.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents
{
    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;
    using Mycelium.Forge.ViewModels.PackageDetails;

    using ReactiveUI;

    /// <summary>
    /// Represents the interactive package archive browser tab component for package details.
    /// </summary>
    public partial class PackageContentsTab : DisposableComponent
    {
        /// <summary>
        /// Tracks the package version identifier already loaded by this component instance.
        /// </summary>
        private Guid loadedVersionId;

        /// <summary>
        /// Gets or sets the view model managing archive loading and preview selection.
        /// </summary>
        [Inject]
        public IPackageContentsTabViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets or sets the package DTO.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public IPackage Package { get; set; }

        /// <summary>
        /// Gets or sets the owning scope DTO.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public IScope Owner { get; set; }

        /// <summary>
        /// Gets or sets the selected package version DTO.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public IPackageVersion PackageVersion { get; set; }

        /// <summary>
        /// Gets a value indicating whether all required component parameters have been supplied.
        /// </summary>
        private bool HasRequiredParameters => this.Package != null && this.Owner != null && this.PackageVersion != null;

        /// <summary>
        /// Gets a value indicating whether the initial archive hierarchy is currently loading.
        /// </summary>
        private bool IsArchiveLoading => this.ViewModel.IsLoading && this.ViewModel.TreeNodes.Count == 0;

        /// <summary>
        /// Gets a value indicating whether an archive loading error occurred.
        /// </summary>
        private bool HasError => !string.IsNullOrWhiteSpace(this.ViewModel.ErrorMessage);

        /// <summary>
        /// Gets the display filename of the package archive.
        /// </summary>
        private string ArchiveFileName => this.ViewModel.Package == null || this.ViewModel.PackageVersion == null
            ? string.Empty
            : $"{this.ViewModel.Package.ShortName}-{this.ViewModel.PackageVersion.GetVersion()}.{this.ViewModel.PackageVersion.FileExtension}";

        /// <summary>
        /// Gets the formatted truncated SHA-256 checksum label of the package archive.
        /// </summary>
        private string TruncatedCheckSum => this.ViewModel.PackageVersion == null
            ? string.Empty
            : FormatTruncatedCheckSum(this.ViewModel.PackageVersion.CheckSum);

        /// <summary>
        /// Gets a value indicating whether a truncated checksum label is available for display.
        /// </summary>
        private bool HasCheckSum => !string.IsNullOrWhiteSpace(this.TruncatedCheckSum);

        /// <summary>
        /// Gets the HTTP download URL for the package archive.
        /// </summary>
        private string DownloadUrl => this.ViewModel.Owner == null || this.ViewModel.Package == null || this.ViewModel.PackageVersion == null
            ? string.Empty
            : ApiRoutes.GetPackageVersionDownloadRoute(this.ViewModel.Owner.ShortName, this.ViewModel.Package.ShortName, this.ViewModel.PackageVersion.GetVersion());

        /// <summary>
        /// Gets a value indicating whether a package archive download URL is available.
        /// </summary>
        private bool HasDownloadUrl => !string.IsNullOrWhiteSpace(this.DownloadUrl);

        /// <summary>
        /// Gets the HTTP raw URL for the currently selected file.
        /// </summary>
        private string SelectedFileRawUrl => this.ViewModel.Owner == null || this.ViewModel.Package == null || this.ViewModel.PackageVersion == null || string.IsNullOrWhiteSpace(this.ViewModel.SelectedNode?.FullPath)
            ? string.Empty
            : ApiRoutes.GetPackageVersionRawFileRoute(this.ViewModel.Owner.ShortName, this.ViewModel.Package.ShortName, this.ViewModel.PackageVersion.GetVersion(), this.ViewModel.SelectedNode.FullPath);

        /// <summary>
        /// Registers the view model for automatic disposal and subscribes to reactive state changes for UI re-rendering.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            this.Disposables.Add(this.ViewModel);

            this.Disposables.Add(this.ViewModel.WhenAnyValue(
                    x => x.IsLoading,
                    x => x.SelectedFilePreview,
                    x => x.SelectedNode)
                .SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged)));
        }

        /// <summary>
        /// Loads the archive hierarchy and default file preview when parameters are supplied.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous parameter update.</returns>
        protected override async Task OnParametersSetAsync()
        {
            await base.OnParametersSetAsync();

            if (!this.HasRequiredParameters)
            {
                return;
            }

            if (this.loadedVersionId == this.PackageVersion.Id)
            {
                return;
            }

            this.loadedVersionId = this.PackageVersion.Id;
            await this.ViewModel.InitializeAsync(this.Package, this.Owner, this.PackageVersion);
        }

        /// <summary>
        /// Formats the package checksum into a compact display label with an ellipsis before the trailing 4 characters.
        /// </summary>
        /// <param name="checkSum">The full SHA-256 hexadecimal checksum string.</param>
        /// <returns>The formatted truncated checksum label.</returns>
        private static string FormatTruncatedCheckSum(string checkSum)
        {
            if (string.IsNullOrWhiteSpace(checkSum))
            {
                return string.Empty;
            }

            return checkSum.Length > 10
                ? $"sha256:{checkSum[..6]}..{checkSum[^4..]}"
                : $"sha256:{checkSum}";
        }

        /// <summary>
        /// Handles selection changes in the archive tree component.
        /// </summary>
        /// <param name="selectedNode">The archive tree node selected by the user.</param>
        private void OnSelectedNodeChanged(ArchiveTreeNode selectedNode)
        {
            this.ViewModel.SelectedNode = selectedNode;
        }

        /// <summary>
        /// Computes the archive summary statistics label displayed in the archive header.
        /// </summary>
        /// <returns>The formatted archive statistics string.</returns>
        private string GetArchiveStatsText()
        {
            if (this.ViewModel.IsTooLarge || this.IsArchiveLoading || this.HasError)
            {
                return this.ViewModel.ArchiveSizeInBytes.FormatFileSize();
            }

            return $"{"file".ToQuantity(this.ViewModel.TotalFileCount)} · {this.ViewModel.ArchiveSizeInBytes.FormatFileSize()}";
        }
    }
}
