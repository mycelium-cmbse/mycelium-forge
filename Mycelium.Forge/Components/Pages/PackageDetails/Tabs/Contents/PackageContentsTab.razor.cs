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
        /// Gets a value indicating whether the package version has a non-empty checksum.
        /// </summary>
        private bool HasCheckSum => !string.IsNullOrWhiteSpace(this.PackageVersion.CheckSum);

        /// <summary>
        /// Gets a value indicating whether the initial archive hierarchy is currently loading.
        /// </summary>
        private bool IsArchiveLoading => this.ViewModel.IsLoading && this.ViewModel.TreeNodes.Count == 0;

        /// <summary>
        /// Gets a value indicating whether an archive loading error occurred.
        /// </summary>
        private bool HasError => !string.IsNullOrWhiteSpace(this.ViewModel.ErrorMessage);

        /// <summary>
        /// Gets the HTTP raw URL for the currently selected file.
        /// </summary>
        private string SelectedFileRawUrl => string.IsNullOrWhiteSpace(this.ViewModel.SelectedNode?.FullPath)
            ? string.Empty
            : ApiRoutes.GetPackageVersionRawFileRoute(this.Owner.ShortName, this.Package.ShortName, this.PackageVersion.GetVersion(), this.ViewModel.SelectedNode.FullPath);

        /// <summary>
        /// Registers the view model for disposal, subscribes to reactive state changes, and initializes the archive browser asynchronously.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            this.Disposables.Add(this.ViewModel);

            this.Disposables.Add(this.ViewModel.WhenAnyValue(
                x => x.IsLoading,
                x => x.SelectedFilePreview, 
                x => x.SelectedNode,
                x => x.ErrorMessage, 
                x => x.IsTooLarge)
                .SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged)));

            if (this.HasRequiredParameters)
            {
                await this.ViewModel.InitializeAsync(this.Package, this.Owner, this.PackageVersion);
            }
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
            var archiveSize = ((long)this.PackageVersion.SizeInBytes).FormatFileSize();

            if (this.ViewModel.IsTooLarge || this.IsArchiveLoading || this.HasError)
            {
                return archiveSize;
            }

            return $"{"file".ToQuantity(this.ViewModel.TotalFileCount)} · {archiveSize}";
        }
    }
}
