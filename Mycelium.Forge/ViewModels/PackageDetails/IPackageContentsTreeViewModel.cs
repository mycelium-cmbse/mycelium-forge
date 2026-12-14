// ------------------------------------------------------------------------------------------------
// <copyright file="IPackageContentsTreeViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.PackageDetails
{
    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Defines the view model contract for the filterable package archive tree component.
    /// </summary>
    public interface IPackageContentsTreeViewModel : IDisposable
    {
        /// <summary>
        /// Gets the root folder and file nodes in the archive tree.
        /// </summary>
        IReadOnlyList<ArchiveTreeNode> TreeNodes { get; }

        /// <summary>
        /// Gets or sets the filter text used to filter files in the tree view.
        /// </summary>
        string SearchText { get; set; }

        /// <summary>
        /// Gets or sets the currently selected archive file node.
        /// </summary>
        ArchiveTreeNode SelectedNode { get; set; }

        /// <summary>
        /// Gets the set of currently expanded directory paths in the tree view.
        /// </summary>
        HashSet<string> ExpandedValues { get; }

        /// <summary>
        /// Initializes the tree view model with the archive hierarchy and initial selected file node.
        /// </summary>
        /// <param name="nodes">The root archive tree nodes.</param>
        /// <param name="initialSelectedNode">The initially selected file node.</param>
        void Initialize(IReadOnlyList<ArchiveTreeNode> nodes, ArchiveTreeNode initialSelectedNode);

        /// <summary>
        /// Updates the set of expanded directory paths following user interaction with the tree view.
        /// </summary>
        /// <param name="expandedValues">The updated set of expanded directory paths.</param>
        void UpdateExpandedValues(HashSet<string> expandedValues);

        /// <summary>
        /// Returns the archive tree nodes filtered by <see cref="SearchText" />.
        /// </summary>
        /// <returns>The full or filtered hierarchy of <see cref="ArchiveTreeNode" /> items.</returns>
        IReadOnlyList<ArchiveTreeNode> GetFilteredTreeNodes();
    }
}
