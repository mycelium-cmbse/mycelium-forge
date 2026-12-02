// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreview.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents
{
    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Renders the preview pane for an individual file selected from a package archive.
    /// </summary>
    public partial class ArchiveFilePreview : ComponentBase
    {
        /// <summary>
        /// Gets or sets the prepared preview model for the selected file.
        /// </summary>
        [Parameter]
        public ArchiveFilePreviewModel Preview { get; set; }

        /// <summary>
        /// Gets or sets the HTTP raw URL for opening or downloading the selected file outside SignalR.
        /// </summary>
        [Parameter]
        public string RawUrl { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the file preview is currently loading.
        /// </summary>
        [Parameter]
        public bool IsLoading { get; set; }

        /// <summary>
        /// Gets a value indicating whether a raw file URL is available for the selected entry.
        /// </summary>
        private bool HasRawUrl => !string.IsNullOrWhiteSpace(this.RawUrl);

        /// <summary>
        /// Gets the image source URL preferring the HTTP raw endpoint over inline base64 data URIs.
        /// </summary>
        private string ImageSource => this.HasRawUrl ? this.RawUrl : this.Preview?.ImageDataUri ?? string.Empty;

        /// <summary>
        /// Gets the fallback message displayed when a file cannot be previewed inline.
        /// </summary>
        /// <returns>The unsupported preview explanation message.</returns>
        private string GetUnsupportedMessage()
        {
            return string.IsNullOrWhiteSpace(this.Preview?.UnsupportedReason)
                ? "This file type cannot be previewed inline."
                : this.Preview.UnsupportedReason;
        }
    }
}
