// ------------------------------------------------------------------------------------------------
// <copyright file="IPublishMetadataViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.Publish
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extractors.Models;

    /// <summary>
    /// Defines the view model contract for managing package metadata, licenses, scopes, and tags during package publishing.
    /// </summary>
    public interface IPublishMetadataViewModel : IDisposable
    {
        /// <summary>
        /// Gets the scopes the current account can publish to.
        /// </summary>
        IReadOnlyList<IScope> ScopeOptions { get; }

        /// <summary>
        /// Gets or sets the scope that owns the package.
        /// </summary>
        IScope SelectedScope { get; set; }

        /// <summary>
        /// Gets the closed set of supported licenses available for selection.
        /// </summary>
        IReadOnlyList<ILicense> AvailableLicenses { get; }

        /// <summary>
        /// Gets or sets the selected applicable licenses for the package version being published.
        /// </summary>
        IReadOnlyList<ILicense> SelectedLicenses { get; set; }

        /// <summary>
        /// Gets the collection of curated tags configured on the Forge.
        /// </summary>
        IReadOnlyList<ITag> CuratedTags { get; }

        /// <summary>
        /// Gets the selected tags applied to the package being published.
        /// </summary>
        IReadOnlyList<ITag> SelectedTags { get; }

        /// <summary>
        /// Gets a value indicating whether loading the existing package tags failed during initialization.
        /// </summary>
        bool HasAppliedTagsLoadFailed { get; }

        /// <summary>
        /// Initializes the metadata view model for publishing a brand-new package.
        /// </summary>
        /// <param name="context">The authenticated user context.</param>
        /// <param name="targetPackage">The <see cref="IPackage" /> being published.</param>
        /// <param name="targetPackageVersion">The <see cref="IPackageVersion" /> being published.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        Task InitializeNewPackageAsync(IUserContext context, IPackage targetPackage, IPackageVersion targetPackageVersion);

        /// <summary>
        /// Initializes the metadata view model for publishing a new version of an existing package.
        /// </summary>
        /// <param name="context">The authenticated user context.</param>
        /// <param name="targetPackage">The <see cref="IPackage" /> being published.</param>
        /// <param name="targetPackageVersion">The <see cref="IPackageVersion" /> being published.</param>
        /// <param name="publishedVersions">The existing published versions ordered newest first.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        Task InitializeExistingPackageAsync(IUserContext context, IPackage targetPackage, IPackageVersion targetPackageVersion, IReadOnlyList<IPackageVersion> publishedVersions);

        /// <summary>
        /// Maps license and topic metadata declared in the extracted manifest onto the metadata state.
        /// </summary>
        /// <param name="manifest">The extracted artefact manifest.</param>
        void ApplyManifestMetadata(IArtifactManifest manifest);

        /// <summary>
        /// Resets <see cref="SelectedLicenses" /> to the latest published version's licenses for existing packages or clears the
        /// selection for new packages, additionally clearing <see cref="SelectedTags" /> for new packages.
        /// </summary>
        void ResetManifestDerivedMetadata();

        /// <summary>
        /// Searches tag suggestions matching the specified query, returning curated matches first.
        /// </summary>
        /// <param name="query">The search query entered by the user.</param>
        /// <param name="token">The <see cref="CancellationToken" /> used to cancel the search.</param>
        /// <returns>A sequence of matching tag names ordered with curated tags first.</returns>
        Task<IEnumerable<string>> SearchTagSuggestionsAsync(string query, CancellationToken token);

        /// <summary>
        /// Normalizes and deduplicates <paramref name="rawTagNames" />, then updates <see cref="SelectedTags" /> by matching
        /// existing selected or curated tags or staging unsaved tags for creation on publish.
        /// </summary>
        /// <param name="rawTagNames">The raw tag names to normalize, deduplicate, and apply.</param>
        void UpdateSelectedTags(IEnumerable<string> rawTagNames);

        /// <summary>
        /// Toggles whether the specified curated tag is currently included in <see cref="SelectedTags" />.
        /// </summary>
        /// <param name="tag">The curated <see cref="ITag" /> to toggle.</param>
        void ToggleCuratedTag(ITag tag);

        /// <summary>
        /// Determines whether the specified tag is currently included in <see cref="SelectedTags" />.
        /// </summary>
        /// <param name="tag">The <see cref="ITag" /> to check.</param>
        /// <returns><see langword="true" /> if the tag is selected; otherwise, <see langword="false" />.</returns>
        bool IsTagSelected(ITag tag);
    }
}
