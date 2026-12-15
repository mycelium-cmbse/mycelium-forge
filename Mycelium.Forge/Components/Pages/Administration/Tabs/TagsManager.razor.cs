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
        /// Gets or sets the CSS class applied to the outer card.
        /// </summary>
        [Parameter]
        public string Class { get; set; }

        /// <summary>
        /// Subscribes to filtered tag list and busy state changes and initializes the view model when the component initializes.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();

            this.Disposables.Add(this.ViewModel.WhenAnyValue(x => x.FilteredTags, x => x.IsBusy).SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged)));

            await this.ViewModel.InitializeViewModel();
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
        private async Task OnAddTag()
        {
            var onResult = new EventCallbackFactory().Create(this, async (TagDialogResult result) => await this.ViewModel.CreateTag(result.Name, result.Curate));

            var parameters = new Dictionary<string, object>
            {
                { nameof(TagDialog.OnResult), onResult }
            };

            var options = new DialogOpenOptions
            {
                Title = "Add tag"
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
        private async Task OnRenameTag(Tag tag)
        {
            var onResult = new EventCallbackFactory().Create(this, async (TagDialogResult result) => await this.ViewModel.RenameTag(tag, result.Name));

            var parameters = new Dictionary<string, object>
            {
                { nameof(TagDialog.Tag), tag },
                { nameof(TagDialog.OnResult), onResult }
            };

            var options = new DialogOpenOptions
            {
                Title = "Rename tag"
            };

            await this.DialogService.OpenAsync<TagDialog>(parameters, options);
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
