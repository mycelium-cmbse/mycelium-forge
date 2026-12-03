// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveTreeItem.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails.Tabs.Contents
{
    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Web;

    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.PackageDetails;

    /// <summary>
    /// Recursively renders an archive folder or file node inside <see cref="PackageContentsTree" />.
    /// </summary>
    public partial class ArchiveTreeItem : ComponentBase
    {
        /// <summary>
        /// The cached keyboard event callback for leaf file nodes.
        /// </summary>
        private EventCallback<KeyboardEventArgs> leafKeyDownHandler;

        /// <summary>
        /// Gets or sets the archive tree node to render.
        /// </summary>
        [Parameter]
        public ArchiveTreeNode Node { get; set; }

        /// <summary>
        /// Gets or sets the currently selected archive tree node for active styling.
        /// </summary>
        [Parameter]
        public ArchiveTreeNode SelectedNode { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when a non-directory file node is clicked or activated.
        /// </summary>
        [Parameter]
        public EventCallback<ArchiveTreeNode> OnFileClicked { get; set; }

        /// <summary>
        /// Gets a value indicating whether this node is the currently selected file.
        /// </summary>
        private bool IsSelected => !this.Node.IsDirectory && this.SelectedNode != null && string.Equals(this.Node.FullPath, this.SelectedNode.FullPath, StringComparison.Ordinal);

        /// <summary>
        /// Gets the keyboard event handler wired only for leaf file nodes to avoid ancestor SignalR round-trips.
        /// </summary>
        private EventCallback<KeyboardEventArgs> LeafKeyDownHandler => this.Node == null || this.Node.IsDirectory
            ? EventCallback<KeyboardEventArgs>.Empty
            : this.leafKeyDownHandler;

        /// <summary>
        /// Initializes the cached keyboard event callback for leaf file nodes.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            this.leafKeyDownHandler = EventCallback.Factory.Create<KeyboardEventArgs>(this, this.HandleItemKeyDown);
        }

        /// <summary>
        /// Handles mouse clicks on the tree item and forwards file selections to <see cref="OnFileClicked" />.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous event callback.</returns>
        private async Task HandleItemClick()
        {
            if (this.Node.IsDirectory)
            {
                return;
            }

            await this.OnFileClicked.InvokeAsync(this.Node);
        }

        /// <summary>
        /// Handles keyboard activation on a focused non-directory file node.
        /// </summary>
        /// <param name="args">The keyboard event arguments.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous event callback.</returns>
        private async Task HandleItemKeyDown(KeyboardEventArgs args)
        {
            if (this.Node.IsDirectory || (args.Key != "Enter" && args.Key != " "))
            {
                return;
            }

            await this.OnFileClicked.InvokeAsync(this.Node);
        }

        /// <summary>
        /// Gets the Lucide icon name representing the node kind.
        /// </summary>
        /// <returns>The icon name string.</returns>
        private string GetIconName()
        {
            return this.Node.IsDirectory ? "folder" : "file";
        }

        /// <summary>
        /// Gets the CSS classes applied to the tree item row.
        /// </summary>
        /// <returns>The computed CSS class string.</returns>
        private string GetItemClass()
        {
            return this.IsSelected
                ? "min-h-[30px] py-0 bg-primary/10 text-primary rounded-md"
                : "min-h-[30px] py-0 rounded-md";
        }

        /// <summary>
        /// Gets the CSS classes applied to the entry display name.
        /// </summary>
        /// <returns>The computed CSS class string.</returns>
        private string GetNameClass()
        {
            if (this.IsSelected)
            {
                return "font-medium text-primary";
            }

            return this.Node.IsDirectory
                ? "font-medium text-foreground"
                : "font-normal text-foreground";
        }

        /// <summary>
        /// Gets the right-aligned metadata text showing child file count for folders or formatted size for files.
        /// </summary>
        /// <returns>The formatted metadata label.</returns>
        private string GetMetaText()
        {
            return this.Node.IsDirectory
                ? "file".ToQuantity(this.Node.FileCount)
                : this.Node.SizeInBytes.FormatFileSize();
        }
    }
}
