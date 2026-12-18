// ------------------------------------------------------------------------------------------------
// <copyright file="TagsManager.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.Administration.Tabs
{
    using BlazorBlueprint.Components;

    using ErrorOr;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Pages.Administration.Dialogs;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.DialogResults;
    using Mycelium.Forge.ViewModels.Administration;

    using ReactiveUI;

    /// <summary>
    /// Administrative component for creating, curating, renaming, and deleting registry tags.
    /// </summary>
    public partial class TagsManager : DisposableComponent
    {
        /// <summary>
        /// The available page size options for the tags table.
        /// </summary>
        private static readonly int[] PageSizeOptions = [10, 20, 50];

        /// <summary>
        /// Gets the available tag curation filter options.
        /// </summary>
        public static IReadOnlyList<TagFilterOption> FilterOptions { get; } =
        [
            TagFilterOption.All,
            TagFilterOption.Curated,
            TagFilterOption.Community
        ];

        /// <summary>
        /// Gets or sets the dialog service used to open tag and confirmation dialogs.
        /// </summary>
        [Inject]
        public DialogService DialogService { get; set; }

        /// <summary>
        /// Gets or sets the view model managing registry tags and curation state.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public ITagsManagerViewModel ViewModel { get; set; }

        /// <summary>
        /// Subscribes to filtered tag list, busy state, and loading state changes when the component initializes.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();

            this.Disposables.Add(this.ViewModel.WhenAnyValue(x => x.FilteredTags, x => x.IsBusy, x => x.IsLoading).SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged)));
        }

        /// <summary>
        /// Gets the action button label for toggling the curated state of a tag.
        /// </summary>
        /// <param name="tag">The <see cref="Tag" /> instance.</param>
        /// <returns><c>"Uncurate"</c> when the tag is curated; otherwise, <c>"Curate"</c>.</returns>
        private string GetCurateButtonLabel(Tag tag)
        {
            return this.ViewModel.IsCurated(tag.Id) ? "Uncurate" : "Curate";
        }

        /// <summary>
        /// Handles changes to the tag search query input.
        /// </summary>
        /// <param name="query">The new search query.</param>
        private void OnSearchQueryChanged(string query)
        {
            this.ViewModel.SearchQuery = query ?? string.Empty;
        }

        /// <summary>
        /// Handles changes to the curation filter dropdown.
        /// </summary>
        /// <param name="filter">The selected filter option.</param>
        private void OnFilterChanged(TagFilterOption filter)
        {
            this.ViewModel.SelectedFilter = filter;
        }

        /// <summary>
        /// Opens the tag dialog in create mode asynchronously.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private Task OnAddTag()
        {
            return this.OpenTagDialogAsync("Add tag", this.OnTagCreated);
        }

        /// <summary>
        /// Creates a tag from the submitted dialog result.
        /// </summary>
        /// <param name="result">The <see cref="TagDialogResult" /> submitted by the tag dialog.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating success or the creation errors.</returns>
        private Task<ErrorOr<Success>> OnTagCreated(TagDialogResult result)
        {
            return this.ViewModel.CreateTag(result.Name, result.Curate);
        }

        /// <summary>
        /// Renames the specified tag from the submitted dialog result.
        /// </summary>
        /// <param name="tag">The tag to rename.</param>
        /// <param name="result">The <see cref="TagDialogResult" /> submitted by the tag dialog.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating success or the rename errors.</returns>
        private Task<ErrorOr<Success>> OnTagRenamed(Tag tag, TagDialogResult result)
        {
            return this.ViewModel.RenameTag(tag, result.Name);
        }

        /// <summary>
        /// Opens the tag dialog with the specified title and submit handler.
        /// </summary>
        /// <param name="title">The dialog title.</param>
        /// <param name="onSubmit">The handler invoked with the submitted <see cref="TagDialogResult" />.</param>
        /// <param name="tag">The tag being edited, or <see langword="null" /> when creating a tag.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OpenTagDialogAsync(string title, Func<TagDialogResult, Task<ErrorOr<Success>>> onSubmit, Tag tag = null)
        {
            var parameters = new Dictionary<string, object>();

            if (tag != null)
            {
                parameters.Add(nameof(TagDialog.Tag), tag);
            }

            parameters.Add(nameof(TagDialog.OnSubmit), onSubmit);

            var options = new DialogOpenOptions
            {
                Title = title
            };

            await this.DialogService.OpenAsync<TagDialog>(parameters, options);
        }

        /// <summary>
        /// Toggles whether the specified tag is curated asynchronously.
        /// </summary>
        /// <param name="tag">The tag to toggle.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OnToggleCurated(Tag tag)
        {
            await this.ViewModel.ToggleCurated(tag);
        }

        /// <summary>
        /// Opens the tag dialog in rename mode for the specified tag asynchronously.
        /// </summary>
        /// <param name="tag">The tag to rename.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private Task OnRenameTag(Tag tag)
        {
            return this.OpenTagDialogAsync("Rename tag", result => this.OnTagRenamed(tag, result), tag);
        }

        /// <summary>
        /// Prompts for confirmation and deletes the specified tag asynchronously.
        /// </summary>
        /// <param name="tag">The tag to delete.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OnDeleteTag(Tag tag)
        {
            var options = new ConfirmDialogOptions
            {
                Destructive = true,
                ConfirmText = "Delete",
                CancelText = "Cancel"
            };

            var result = await this.DialogService.ConfirmAsync("Delete tag", $"Are you sure you want to delete '{tag.Name}'? It will be removed from all packages.", options);

            if (result.Confirmed)
            {
                await this.ViewModel.DeleteTag(tag);
            }
        }
    }
}
