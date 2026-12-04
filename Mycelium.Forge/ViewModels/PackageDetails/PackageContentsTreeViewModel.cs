// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTreeViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.PackageDetails
{
    using Mycelium.Forge.Models.PackageDetails;

    using ReactiveUI;

    /// <summary>
    /// Provides tree filtering and file selection state for
    /// <see cref="Components.Pages.PackageDetails.Tabs.Contents.PackageContentsTree" />.
    /// </summary>
    public class PackageContentsTreeViewModel : DisposableViewModel, IPackageContentsTreeViewModel
    {
        /// <summary>
        /// The cached list of archive tree nodes matching the active search filter.
        /// </summary>
        private IReadOnlyList<ArchiveTreeNode> filteredTreeNodes = [];

        /// <summary>
        /// Initializes a new instance of the <see cref="PackageContentsTreeViewModel" /> class.
        /// </summary>
        public PackageContentsTreeViewModel()
        {
            this.Disposables.Add(this.WhenAnyValue(x => x.SearchText).Subscribe(this.ApplySearchFilter));
        }

        /// <summary>
        /// Gets the root folder and file nodes in the archive tree.
        /// </summary>
        public IReadOnlyList<ArchiveTreeNode> TreeNodes { get; private set; } = [];

        /// <summary>
        /// Gets or sets the filter text used to filter files in the tree view.
        /// </summary>
        public string SearchText
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        } = string.Empty;

        /// <summary>
        /// Gets or sets the currently selected archive file node.
        /// </summary>
        public ArchiveTreeNode SelectedNode
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        /// <summary>
        /// Gets the set of currently expanded directory paths in the tree view.
        /// </summary>
        public HashSet<string> ExpandedValues { get; private set; } = new(StringComparer.Ordinal);

        /// <summary>
        /// Initializes the tree view model with the archive hierarchy and initial selected file node.
        /// </summary>
        /// <param name="nodes">The root archive tree nodes.</param>
        /// <param name="initialSelectedNode">The initially selected file node.</param>
        public void Initialize(IReadOnlyList<ArchiveTreeNode> nodes, ArchiveTreeNode initialSelectedNode)
        {
            this.TreeNodes = nodes ?? [];
            this.filteredTreeNodes = this.TreeNodes;
            this.SelectedNode = initialSelectedNode;

            HashSet<string> allDirectories = new(StringComparer.Ordinal);
            CollectDirectoryPaths(this.TreeNodes, allDirectories);
            this.ExpandedValues = allDirectories;

            this.SearchText = string.Empty;
        }

        /// <summary>
        /// Updates the set of expanded directory paths following user interaction with the tree view.
        /// </summary>
        /// <param name="expandedValues">The updated set of expanded directory paths.</param>
        public void UpdateExpandedValues(HashSet<string> expandedValues)
        {
            this.ExpandedValues = expandedValues ?? new HashSet<string>(StringComparer.Ordinal);
        }

        /// <summary>
        /// Returns the archive tree nodes filtered by <see cref="SearchText" />.
        /// </summary>
        /// <returns>The full or filtered hierarchy of <see cref="ArchiveTreeNode" /> items.</returns>
        public IReadOnlyList<ArchiveTreeNode> GetFilteredTreeNodes()
        {
            return this.filteredTreeNodes;
        }

        /// <summary>
        /// Recursively filters archive tree nodes by matching file names or paths while preserving matching ancestor folders.
        /// </summary>
        /// <param name="nodes">The source nodes to filter.</param>
        /// <param name="filter">The trimmed search filter string.</param>
        /// <returns>A list of matching <see cref="ArchiveTreeNode" /> instances.</returns>
        private static List<ArchiveTreeNode> FilterNodes(IReadOnlyList<ArchiveTreeNode> nodes, string filter)
        {
            List<ArchiveTreeNode> filtered = [];

            foreach (var node in nodes)
            {
                if (!node.IsDirectory)
                {
                    if (node.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) || node.FullPath.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    {
                        filtered.Add(node);
                    }

                    continue;
                }

                var matchingChildren = FilterNodes(node.Children, filter);

                if (matchingChildren.Count > 0)
                {
                    filtered.Add(new ArchiveTreeNode
                    {
                        Name = node.Name,
                        FullPath = node.FullPath,
                        IsDirectory = true,
                        FileCount = CountFiles(matchingChildren),
                        Children = matchingChildren
                    });
                }
            }

            return filtered;
        }

        /// <summary>
        /// Counts the total number of file nodes within a filtered subtree.
        /// </summary>
        /// <param name="nodes">The nodes to count recursively.</param>
        /// <returns>The total number of descendant file nodes.</returns>
        private static int CountFiles(IReadOnlyList<ArchiveTreeNode> nodes)
        {
            var count = 0;

            foreach (var node in nodes)
            {
                count += node.IsDirectory ? node.FileCount : 1;
            }

            return count;
        }

        /// <summary>
        /// Recursively collects all directory node paths from the supplied hierarchy.
        /// </summary>
        /// <param name="nodes">The nodes to inspect.</param>
        /// <param name="collector">The destination set for directory paths.</param>
        private static void CollectDirectoryPaths(IReadOnlyList<ArchiveTreeNode> nodes, HashSet<string> collector)
        {
            foreach (var node in nodes)
            {
                if (!node.IsDirectory)
                {
                    continue;
                }

                collector.Add(node.FullPath);
                CollectDirectoryPaths(node.Children, collector);
            }
        }

        /// <summary>
        /// Filters the archive tree nodes and expands matching ancestor directory paths when <see cref="SearchText" /> changes.
        /// </summary>
        /// <param name="searchText">The updated search filter text.</param>
        private void ApplySearchFilter(string searchText)
        {
            var normalizedSearchText = searchText ?? string.Empty;

            if (string.IsNullOrWhiteSpace(normalizedSearchText))
            {
                this.filteredTreeNodes = this.TreeNodes;
                return;
            }

            var filter = normalizedSearchText.Trim();
            this.filteredTreeNodes = FilterNodes(this.TreeNodes, filter);

            HashSet<string> expanded = new(this.ExpandedValues, StringComparer.Ordinal);
            CollectDirectoryPaths(this.filteredTreeNodes, expanded);
            this.ExpandedValues = expanded;
        }
    }
}
