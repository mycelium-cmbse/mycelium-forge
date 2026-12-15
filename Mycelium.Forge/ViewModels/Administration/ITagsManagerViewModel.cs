// ------------------------------------------------------------------------------------------------
// <copyright file="ITagsManagerViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.Administration
{
    using DynamicData;

    using ErrorOr;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Enums;

    /// <summary>
    /// Defines the view model contract for administering registry tags and curated tags.
    /// </summary>
    public interface ITagsManagerViewModel
    {
        /// <summary>
        /// Gets the observable source list of all <see cref="Tag" /> entities in the registry.
        /// </summary>
        SourceList<Tag> Tags { get; }

        /// <summary>
        /// Gets the filtered and sorted list of tags matching the active search query and category filter.
        /// </summary>
        IReadOnlyList<Tag> FilteredTags { get; }

        /// <summary>
        /// Gets or sets the search query used to filter tags by name.
        /// </summary>
        string SearchQuery { get; set; }

        /// <summary>
        /// Gets or sets the selected curation category filter option.
        /// </summary>
        TagFilterOption SelectedFilter { get; set; }

        /// <summary>
        /// Gets the total number of curated tags currently present in the registry.
        /// </summary>
        int CuratedCount { get; }

        /// <summary>
        /// Gets a value indicating whether an asynchronous tag operation is currently executing.
        /// </summary>
        bool IsBusy { get; }

        /// <summary>
        /// Gets a value indicating whether the current user is permitted to manage tags.
        /// </summary>
        bool CanManageTags { get; }

        /// <summary>
        /// Gets a value indicating whether the view model has completed initial loading.
        /// </summary>
        bool IsInitialized { get; }

        /// <summary>
        /// Determines whether the tag with the specified identifier is curated on the Forge.
        /// </summary>
        /// <param name="tagId">The tag identifier to check.</param>
        /// <returns><see langword="true" /> if the tag is curated; otherwise, <see langword="false" />.</returns>
        bool IsCurated(Guid tagId);

        /// <summary>
        /// Initializes the view model state and loads all tags and curated tag assignments asynchronously.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        Task InitializeViewModel();

        /// <summary>
        /// Creates a new tag asynchronously, optionally marking it as curated.
        /// </summary>
        /// <param name="name">The normalized tag name.</param>
        /// <param name="curate">Whether to also add the newly created tag to the Forge's curated tags.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating the outcome of the operation.</returns>
        Task<ErrorOr<Success>> CreateTag(string name, bool curate = false);

        /// <summary>
        /// Toggles whether the specified tag is included in the Forge's curated tags asynchronously.
        /// </summary>
        /// <param name="tag">The <see cref="Tag" /> whose curated state should be toggled.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating the outcome of the operation.</returns>
        Task<ErrorOr<Success>> ToggleCurated(Tag tag);

        /// <summary>
        /// Renames the specified tag asynchronously.
        /// </summary>
        /// <param name="tag">The existing <see cref="Tag" /> to rename.</param>
        /// <param name="newName">The normalized new tag name.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating the outcome of the operation.</returns>
        Task<ErrorOr<Success>> RenameTag(Tag tag, string newName);

        /// <summary>
        /// Deletes the specified tag from the registry asynchronously.
        /// </summary>
        /// <param name="tag">The <see cref="Tag" /> to delete.</param>
        /// <returns>An <see cref="ErrorOr{Success}" /> indicating the outcome of the operation.</returns>
        Task<ErrorOr<Success>> DeleteTag(Tag tag);
    }
}
