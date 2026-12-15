// ------------------------------------------------------------------------------------------------
// <copyright file="PublishMetadataStep.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.Publish.Steps
{
    using BlazorBlueprint.Components;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Helpers;
    using Mycelium.Forge.Dal.AutoGenDtoValidator;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Extractors.Enums;
    using Mycelium.Forge.Models.Publish;
    using Mycelium.Forge.Services;
    using Mycelium.Forge.ViewModels.Publish;

    /// <summary>
    /// Represents the second step (package metadata) component of the package publishing wizard.
    /// </summary>
    public partial class PublishMetadataStep : ComponentBase
    {
        /// <summary>
        /// The available package visibility options.
        /// </summary>
        private static readonly IReadOnlyList<VisibilityKind> VisibilityOptions = Enum.GetValues<VisibilityKind>();

        /// <summary>
        /// The guidance information card configuration for the package metadata step.
        /// </summary>
        private static readonly InformationCardModel StepInformationCard = new()
        {
            Title = "NEXT: VALIDATION",
            Items =
            [
                "Forge checks the manifest, the version and your permission on the scope.",
                "Dependencies, licence and README are checked too.",
                "Nothing is published yet. You confirm on the last step."
            ],
            HelpText = "Blocking checks stop the release. Warnings never do.",
            LinkText = "Read the publishing guide \u2192",
            LinkHref = "/docs/publishing"
        };

        /// <summary>
        /// Gets or sets the view model for the package publishing page.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public IPublishViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when returning to the previous step.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public EventCallback OnBack { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when proceeding to the validation step.
        /// </summary>
        [Parameter]
        public EventCallback OnContinue { get; set; }

        /// <summary>
        /// Gets or sets the callback invoked when replacing the uploaded artefact.
        /// </summary>
        [Parameter]
        public EventCallback OnReplaceArtefact { get; set; }

        /// <summary>
        /// Gets the validation manager handling field validation states for the metadata form.
        /// </summary>
        public ValidationManager ValidationManager { get; } = new();

        /// <summary>
        /// Gets a value indicating whether the staged artefact is a Kpar archive whose metadata is declared by the manifest.
        /// </summary>
        public bool IsKpar => this.ViewModel.StagedArtefact.Kind == ArtifactKind.Kpar;

        /// <summary>
        /// Gets a value indicating whether package metadata fields are read-only for the current user.
        /// </summary>
        public bool IsPackageMetadataReadOnly => this.ViewModel.IsExistingPackage && !this.ViewModel.CanUpdateExistingPackage;

        /// <summary>
        /// Gets a value indicating whether the tag controls are read-only, either because package metadata is read-only or loading
        /// the existing tags failed.
        /// </summary>
        public bool IsTagsReadOnly => this.IsPackageMetadataReadOnly || this.ViewModel.MetadataViewModel.HasAppliedTagsLoadFailed;

        /// <summary>
        /// Gets a value indicating whether the package name field is disabled.
        /// </summary>
        public bool IsPackageNameDisabled => this.IsKpar || this.IsPackageMetadataReadOnly;

        /// <summary>
        /// Gets a value indicating whether the selected scope is verified.
        /// </summary>
        public bool IsSelectedScopeVerified => this.ViewModel.MetadataViewModel.SelectedScope?.IsVerified() ?? false;

        /// <summary>
        /// Gets a value indicating whether the selected scope is an organization.
        /// </summary>
        public bool IsScopeOrganization => this.ViewModel.MetadataViewModel.SelectedScope is IOrganization;

        /// <summary>
        /// Gets a value indicating whether at least one applicable license has been selected.
        /// </summary>
        public bool HasSelectedLicenses => this.ViewModel.MetadataViewModel.SelectedLicenses is { Count: > 0 };

        /// <summary>
        /// Gets a value indicating whether any curated tags are configured for quick-pick selection.
        /// </summary>
        public bool HasCuratedTags => this.ViewModel.MetadataViewModel.CuratedTags is { Count: > 0 };

        /// <summary>
        /// Gets the normalized names of the currently selected tags for binding to <see cref="BbTagInput" />.
        /// </summary>
        /// <returns>A list of normalized tag names for the currently selected tags.</returns>
        public List<string> GetSelectedTagNames()
        {
            return [.. this.ViewModel.MetadataViewModel.SelectedTags.Select(tag => tag.Name)];
        }

        /// <summary>
        /// Gets the formatted `@scope/packageName` coordinate string for display.
        /// </summary>
        /// <returns>The formatted package coordinate string.</returns>
        public string GetScopePackageCoordinate()
        {
            return $"{this.ViewModel.MetadataViewModel.SelectedScope.GetDisplayShortName()}/{this.ViewModel.Package.ShortName}";
        }

        /// <summary>
        /// Determines whether a visibility option is disabled for the currently selected scope.
        /// </summary>
        /// <param name="visibility">The visibility option to evaluate.</param>
        /// <returns><see langword="true" /> if the option is disabled; otherwise, <see langword="false" />.</returns>
        public bool IsVisibilityItemDisabled(VisibilityKind visibility)
        {
            return visibility == VisibilityKind.INTERNAL && !this.IsScopeOrganization;
        }

        /// <summary>
        /// Handles advancing to the validation step by validating all mandatory metadata fields first.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        public async Task HandleContinue()
        {
            var isVersionValid = !string.IsNullOrWhiteSpace(this.ViewModel.PackageVersion.Version) && SemanticVersion.VersionFormatRegex().IsMatch(this.ViewModel.PackageVersion.Version);

            this.ValidationManager.Check(nameof(IPackageVersion.Version), isVersionValid, "Version must follow SemVer 2.0.0 format (e.g. 1.0.0).");

            if (!this.ViewModel.IsExistingPackage)
            {
                var isShortNameValid = !string.IsNullOrWhiteSpace(this.ViewModel.Package.ShortName) && PackageValidator.ShortNameFormatRegex().IsMatch(this.ViewModel.Package.ShortName);

                this.ValidationManager
                    .Check(nameof(IScope), this.ViewModel.MetadataViewModel.SelectedScope != null, "Scope selection is required.")
                    .Check(nameof(IPackage.ShortName), isShortNameValid, "Short name must start and end with an alphanumeric character and contain only lowercase alphanumeric characters and hyphens.");
            }

            if (!this.IsPackageMetadataReadOnly)
            {
                this.ValidationManager
                    .Check(nameof(IPackage.Name), !string.IsNullOrWhiteSpace(this.ViewModel.Package.Name), "Package name is required.")
                    .Check(nameof(IPackage.Description), !string.IsNullOrWhiteSpace(this.ViewModel.Package.Description), "Description is required.")
                    .Check(nameof(IPackage.HomepageUrl), IsValidOptionalHttpUrl(this.ViewModel.Package.HomepageUrl), "Homepage URL must be a valid absolute http or https URL.")
                    .Check(nameof(IPackage.DocumentationUrl), IsValidOptionalHttpUrl(this.ViewModel.Package.DocumentationUrl), "Documentation URL must be a valid absolute http or https URL.")
                    .Check(nameof(IPackage.RepositoryUrl), IsValidOptionalHttpUrl(this.ViewModel.Package.RepositoryUrl), "Repository URL must be a valid absolute http or https URL.");
            }

            if (!this.ValidationManager.IsValid)
            {
                return;
            }

            await this.OnContinue.InvokeAsync();
        }

        /// <summary>
        /// Handles changes to the package scope selection.
        /// </summary>
        /// <param name="scope">The selected scope value.</param>
        public void OnScopeChanged(IScope scope)
        {
            this.ViewModel.MetadataViewModel.SelectedScope = scope;
            this.ValidationManager.ClearError(nameof(IScope));

            if (!this.ViewModel.IsExistingPackage && scope != null)
            {
                this.ViewModel.Package.Visibility = scope.DefaultPackageVisibility;
            }
        }

        /// <summary>
        /// Handles changes to the package short name input value.
        /// </summary>
        /// <param name="shortName">The new package short name value.</param>
        public void OnPackageShortNameChanged(string shortName)
        {
            this.ViewModel.Package.ShortName = shortName;
            this.ValidationManager.ClearError(nameof(IPackage.ShortName));
        }

        /// <summary>
        /// Handles changes to the package name input value.
        /// </summary>
        /// <param name="packageName">The new package name value.</param>
        public void OnPackageNameChanged(string packageName)
        {
            this.ViewModel.Package.Name = packageName;
            this.ValidationManager.ClearError(nameof(IPackage.Name));
        }

        /// <summary>
        /// Handles changes to the package version input value.
        /// </summary>
        /// <param name="version">The new package version value.</param>
        public void OnVersionChanged(string version)
        {
            this.ViewModel.PackageVersion.Version = version;
            this.ValidationManager.ClearError(nameof(IPackageVersion.Version));
            this.ValidationManager.ClearError(nameof(IPackageVersion.ReleaseNotes));
        }

        /// <summary>
        /// Handles changes to the package release notes input value.
        /// </summary>
        /// <param name="releaseNotes">The new release notes value.</param>
        public void OnReleaseNotesChanged(string releaseNotes)
        {
            this.ViewModel.PackageVersion.ReleaseNotes = releaseNotes;
            this.ValidationManager.ClearError(nameof(IPackageVersion.ReleaseNotes));
        }

        /// <summary>
        /// Handles changes to the package release README Markdown content.
        /// </summary>
        /// <param name="readme">The new README Markdown value.</param>
        public void OnReadmeChanged(string readme)
        {
            this.ViewModel.PackageVersion.Readme = readme;
            this.ValidationManager.ClearError(nameof(IPackageVersion.Readme));
        }

        /// <summary>
        /// Handles changes to the package description input value.
        /// </summary>
        /// <param name="description">The new description value.</param>
        public void OnDescriptionChanged(string description)
        {
            this.ViewModel.Package.Description = description;
            this.ValidationManager.ClearError(nameof(IPackage.Description));
        }

        /// <summary>
        /// Handles changes to the package homepage URL input value.
        /// </summary>
        /// <param name="homepageUrl">The new homepage URL value.</param>
        public void OnHomepageUrlChanged(string homepageUrl)
        {
            this.ViewModel.Package.HomepageUrl = homepageUrl;
            this.ValidationManager.ClearError(nameof(IPackage.HomepageUrl));
        }

        /// <summary>
        /// Handles changes to the package documentation URL input value.
        /// </summary>
        /// <param name="documentationUrl">The new documentation URL value.</param>
        public void OnDocumentationUrlChanged(string documentationUrl)
        {
            this.ViewModel.Package.DocumentationUrl = documentationUrl;
            this.ValidationManager.ClearError(nameof(IPackage.DocumentationUrl));
        }

        /// <summary>
        /// Handles changes to the package repository URL input value.
        /// </summary>
        /// <param name="repositoryUrl">The new repository URL value.</param>
        public void OnRepositoryUrlChanged(string repositoryUrl)
        {
            this.ViewModel.Package.RepositoryUrl = repositoryUrl;
            this.ValidationManager.ClearError(nameof(IPackage.RepositoryUrl));
        }

        /// <summary>
        /// Handles changes to the package license selection.
        /// </summary>
        /// <param name="licenses">The updated collection of selected <see cref="ILicense" /> entities.</param>
        public void OnLicensesChanged(IEnumerable<ILicense> licenses)
        {
            this.ViewModel.MetadataViewModel.SelectedLicenses = [.. licenses ?? []];
        }

        /// <summary>
        /// Handles changes to the package visibility selection.
        /// </summary>
        /// <param name="visibility">The selected visibility setting.</param>
        public void OnVisibilityChanged(VisibilityKind visibility)
        {
            this.ViewModel.Package.Visibility = visibility;
        }

        /// <summary>
        /// Handles changes to the package tags collection.
        /// </summary>
        /// <param name="tags">The updated list of tags.</param>
        public void OnTagsChanged(IReadOnlyList<string> tags)
        {
            this.ViewModel.MetadataViewModel.UpdateSelectedTags(TagNormalizer.NormalizeAndDeduplicate(tags));
        }

        /// <summary>
        /// Toggles a curated quick-pick tag on the package being published.
        /// </summary>
        /// <param name="tag">The curated <see cref="ITag" /> to toggle.</param>
        public void OnToggleCuratedTag(ITag tag)
        {
            this.ViewModel.MetadataViewModel.ToggleCuratedTag(tag);
        }

        /// <summary>
        /// Gets the button visual variant for a curated quick-pick tag chip based on whether it is currently selected.
        /// </summary>
        /// <param name="tag">The curated <see cref="ITag" />.</param>
        /// <returns><see cref="ButtonVariant.Default" /> when selected; otherwise, <see cref="ButtonVariant.Outline" />.</returns>
        public ButtonVariant GetCuratedTagVariant(ITag tag)
        {
            return this.ViewModel.MetadataViewModel.IsTagSelected(tag) ? ButtonVariant.Default : ButtonVariant.Outline;
        }

        /// <summary>
        /// Validates whether a raw tag string is valid once normalized.
        /// </summary>
        /// <param name="tag">The raw tag value entered by the user.</param>
        /// <returns>
        /// <see langword="true" /> if the normalized tag satisfies length and format constraints; otherwise,
        /// <see langword="false" />.
        /// </returns>
        private static bool IsTagValid(string tag)
        {
            return TagNormalizer.IsValidNormalized(TagNormalizer.Normalize(tag));
        }

        /// <summary>
        /// Determines whether an optional URL value is empty or a valid absolute HTTP or HTTPS URL.
        /// </summary>
        /// <param name="url">The URL value to validate.</param>
        /// <returns><c>true</c> if the URL is null/empty or valid; otherwise, <c>false</c>.</returns>
        private static bool IsValidOptionalHttpUrl(string url)
        {
            return string.IsNullOrEmpty(url) || UrlValidator.IsValidHttpUrl(url);
        }

        /// <summary>
        /// Queries matching tag suggestions asynchronously for the tag autocomplete input.
        /// </summary>
        /// <param name="query">The search query entered by the user.</param>
        /// <param name="token">The <see cref="CancellationToken" /> used to cancel the search.</param>
        /// <returns>A sequence of matching tag names ordered with curated tags first.</returns>
        private Task<IEnumerable<string>> OnSearchTagSuggestions(string query, CancellationToken token)
        {
            return this.ViewModel.MetadataViewModel.SearchTagSuggestionsAsync(query, token);
        }

        /// <summary>
        /// Gets the description and format guidance for the version field.
        /// </summary>
        /// <returns>The version field description string.</returns>
        private string GetVersionDescription()
        {
            return this.ViewModel.IsExistingPackage && this.ViewModel.ExistingVersions is { Count: > 0 }
                ? $"SemVer 2.0.0 format. Latest published version is {this.ViewModel.ExistingVersions[0].Version}"
                : "SemVer 2.0.0 format (e.g. 1.0.0).";
        }
    }
}
