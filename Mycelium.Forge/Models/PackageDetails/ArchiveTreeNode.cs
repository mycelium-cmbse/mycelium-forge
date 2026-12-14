// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveTreeNode.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Models.PackageDetails
{
    /// <summary>
    /// Represents a single folder or file node inside a package archive hierarchy.
    /// </summary>
    public class ArchiveTreeNode
    {
        /// <summary>
        /// Gets or sets the display name of the folder or file.
        /// </summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the normalized relative path of the entry inside the archive.
        /// </summary>
        public string FullPath { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether this node represents a directory.
        /// </summary>
        public bool IsDirectory { get; set; }

        /// <summary>
        /// Gets or sets the uncompressed size of the file in bytes.
        /// </summary>
        public long SizeInBytes { get; set; }

        /// <summary>
        /// Gets or sets the total number of descendant files contained in a directory node.
        /// </summary>
        public int FileCount { get; set; }

        /// <summary>
        /// Gets or sets the child nodes contained within this directory node.
        /// </summary>
        public List<ArchiveTreeNode> Children { get; set; } = [];
    }
}
