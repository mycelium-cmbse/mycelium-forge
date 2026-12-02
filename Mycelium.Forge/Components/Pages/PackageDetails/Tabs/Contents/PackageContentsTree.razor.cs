// ------------------------------------------------------------------------------------------------
// <copyright file="PackageContentsTree.razor.cs" company="Starion Group S.A.">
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
    using Mycelium.Forge.ViewModels.PackageDetails;

    /// <summary>
    /// Renders the filterable archive file tree sidebar inside <see cref="PackageContentsTab" />.
    /// </summary>
    public partial class PackageContentsTree : DisposableComponent
    {
        /// <summary>
        /// Tracks the last <see cref="Nodes" /> reference passed into <see cref="IPackageContentsTreeViewModel.Initialize" />.
        /// </summary>
        private IReadOnlyList<ArchiveTreeNode> initializedNodes;

        /// <summary>
        /// Gets or sets the view model managing tree filtering and selection state.
        /// </summary>
        [Inject]
        public IPackageContentsTreeViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets or sets the root folder and file nodes of the package archive.
        /// </summary>
        [Parameter]
        public IReadOnlyList<ArchiveTreeNode> Nodes { get; set; } = [];

        /// <summary>
        /// Gets or sets the initially selected archive file node.
        /// </summary>
        [Parameter]
        public ArchiveTreeNode InitialSelectedNode { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when the user selects a non-directory file node.
        /// </summary>
        [Parameter]
        public EventCallback<ArchiveTreeNode> OnFileSelected { get; set; }

        /// <summary>
        /// Gets the currently filtered archive tree nodes.
        /// </summary>
        private IReadOnlyList<ArchiveTreeNode> FilteredNodes => this.ViewModel.GetFilteredTreeNodes();

        /// <summary>
        /// Gets a value indicating whether the archive contains no entries.
        /// </summary>
        private bool IsTreeEmpty => this.ViewModel.TreeNodes.Count == 0;

        /// <summary>
        /// Gets a value indicating whether the active search filter matched no entries.
        /// </summary>
        private bool IsFilterEmpty => this.FilteredNodes.Count == 0;

        /// <summary>
        /// Registers the view model for automatic disposal with this component.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            this.Disposables.Add(this.ViewModel);
        }

        /// <summary>
        /// Synchronizes the tree view model when a new <see cref="Nodes" /> reference is supplied.
        /// </summary>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            if (!ReferenceEquals(this.initializedNodes, this.Nodes))
            {
                this.initializedNodes = this.Nodes;
                this.ViewModel.Initialize(this.Nodes, this.InitialSelectedNode);
            }
            else if (this.ViewModel.SelectedNode == null && this.InitialSelectedNode != null)
            {
                this.ViewModel.SelectedNode = this.InitialSelectedNode;
            }
        }

        /// <summary>
        /// Handles changes to the archive filter input.
        /// </summary>
        /// <param name="searchText">The updated search filter text.</param>
        private void OnFilterChanged(string searchText)
        {
            this.ViewModel.SearchText = searchText ?? string.Empty;
        }

        /// <summary>
        /// Handles changes to the expanded directory set when the user expands or collapses folders.
        /// </summary>
        /// <param name="expandedValues">The updated set of expanded directory paths.</param>
        private void OnExpandedValuesChanged(HashSet<string> expandedValues)
        {
            this.ViewModel.UpdateExpandedValues(expandedValues);
        }

        /// <summary>
        /// Handles selection changes for non-directory files and notifies <see cref="OnFileSelected" />.
        /// </summary>
        /// <param name="selectedNode">The archive tree node selected by the user.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous notification.</returns>
        private async Task OnSelectedNodeChanged(ArchiveTreeNode selectedNode)
        {
            if (selectedNode == null || selectedNode.IsDirectory)
            {
                return;
            }

            if (this.ViewModel.SelectedNode != null && string.Equals(this.ViewModel.SelectedNode.FullPath, selectedNode.FullPath, StringComparison.Ordinal))
            {
                return;
            }

            this.ViewModel.SelectedNode = selectedNode;
            await this.OnFileSelected.InvokeAsync(this.ViewModel.SelectedNode);
        }
    }
}
