// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionsTab.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails.Tabs
{
    using BlazorBlueprint.Components;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components.Common;
    using Mycelium.Forge.ViewModels.Rows;

    /// <summary>
    /// Represents the release versions history tab component for package details.
    /// </summary>
    public partial class PackageVersionsTab : ComponentBase
    {
        /// <summary>
        /// The default number of versions displayed per page in the versions table.
        /// </summary>
        private const int PageSize = 10;

        /// <summary>
        /// Gets or sets the dialog service used to display the release notes modal.
        /// </summary>
        [Inject]
        public DialogService DialogService { get; set; }

        /// <summary>
        /// Gets or sets the collection of published package version DTOs for the package.
        /// </summary>
        [Parameter]
        public List<PackageVersion> Versions { get; set; } = [];

        /// <summary>
        /// Gets or sets the owning scope DTO.
        /// </summary>
        [Parameter]
        public IScope Owner { get; set; }

        /// <summary>
        /// Gets or sets the package DTO.
        /// </summary>
        [Parameter]
        public IPackage Package { get; set; }

        /// <summary>
        /// Gets the generated display row view models for the versions table.
        /// </summary>
        private List<PackageVersionRowViewModel> VersionRows { get; set; } = [];

        /// <summary>
        /// Gets a value indicating whether pagination controls should be shown.
        /// </summary>
        private bool HasPagination => this.VersionRows.Count > PageSize;

        /// <summary>
        /// Method invoked when the component has received parameters from its parent in
        /// the render tree, and the incoming values have been assigned to properties.
        /// </summary>
        /// <remarks>
        /// <see cref="PackageDetails" /> renders with static SSR while this tab runs with InteractiveServer, so Blazor
        /// JSON-serializes component parameters across the boundary. Receiving concrete public DTOs and building
        /// <see cref="PackageVersionRowViewModel" /> instances here keeps the row view model free of JSON serialization
        /// attributes while preserving its private constructor and init-only properties.
        /// </remarks>
        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            this.VersionRows = this.Versions?.Count > 0
                ? [.. PackageVersionRowViewModel.GenerateRows(this.Versions, [this.Package, this.Owner])]
                : [];
        }

        /// <summary>
        /// Opens the <see cref="TextDialog" /> displaying the release notes for the specified version.
        /// </summary>
        /// <param name="version">The selected package version row view model.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OpenReleaseNotesDialog(PackageVersionRowViewModel version)
        {
            var parameters = new Dictionary<string, object>
            {
                { nameof(TextDialog.Text), version.ReleaseNotes },
                { nameof(TextDialog.AdditionalClasses), "text-sm" }
            };

            var options = new DialogOpenOptions
            {
                Title = $"Release notes \u2014 {version.Version}",
                Size = DialogSize.Large
            };

            await this.DialogService.OpenAsync<TextDialog>(parameters, options);
        }
    }
}
