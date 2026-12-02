// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreviewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Models.PackageDetails
{
    using Mycelium.Forge.Enums;

    /// <summary>
    /// Represents the prepared preview payload for a selected archive file entry.
    /// </summary>
    public class ArchiveFilePreviewModel
    {
        /// <summary>
        /// Gets or sets the file name without directory path segments.
        /// </summary>
        public string FileName { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the normalized relative path of the file inside the archive.
        /// </summary>
        public string FullPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the uncompressed size of the file in bytes.
        /// </summary>
        public long SizeInBytes { get; set; }

        /// <summary>
        /// Gets or sets the preview rendering kind for the file.
        /// </summary>
        public ArchiveFilePreviewKind PreviewKind { get; set; }

        /// <summary>
        /// Gets or sets the text lines for virtualized monospace rendering.
        /// </summary>
        public ICollection<string> Lines { get; set; } = [];

        /// <summary>
        /// Gets or sets the rendered HTML content for Markdown previews.
        /// </summary>
        public string RenderedHtml { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the data URI for inline image previews.
        /// </summary>
        public string ImageDataUri { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the explanatory message when a file cannot be previewed inline.
        /// </summary>
        public string UnsupportedReason { get; set; } = string.Empty;
    }
}
