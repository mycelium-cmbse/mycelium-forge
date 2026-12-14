// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveFilePreviewKind.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Enums
{
    /// <summary>
    /// Identifies the rendering mode used to preview an entry inside a package archive.
    /// </summary>
    public enum ArchiveFilePreviewKind
    {
        /// <summary>
        /// Plain text or source code rendered line-by-line in a virtualized monospace viewer.
        /// </summary>
        Text,

        /// <summary>
        /// JSON document pretty-printed and rendered line-by-line in a virtualized monospace viewer.
        /// </summary>
        Json,

        /// <summary>
        /// Markdown document rendered as formatted HTML.
        /// </summary>
        Markdown,

        /// <summary>
        /// Raster or vector image rendered inline.
        /// </summary>
        Image,

        /// <summary>
        /// Binary or unsupported file that cannot be previewed inline.
        /// </summary>
        Unsupported
    }
}
