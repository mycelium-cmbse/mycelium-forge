// ------------------------------------------------------------------------------------------------
// <copyright file="PackageOverviewTab.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails.Tabs
{
    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Represents the overview and usage README tab component for package details.
    /// </summary>
    public partial class PackageOverviewTab : ComponentBase
    {
        /// <summary>
        /// Gets or sets the package DTO.
        /// </summary>
        [Parameter]
        public IPackage Package { get; set; }

        /// <summary>
        /// Gets or sets the currently selected package version DTO.
        /// </summary>
        [Parameter]
        public IPackageVersion Version { get; set; }

        /// <summary>
        /// Gets a value indicating whether the selected version includes README content.
        /// </summary>
        public bool HasReadme => !string.IsNullOrWhiteSpace(this.Version?.Readme);

        /// <summary>
        /// Converts the release README Markdown content into sanitized HTML markup.
        /// </summary>
        /// <returns>The rendered and sanitized HTML markup.</returns>
        private MarkupString GetRenderedReadme()
        {
            return MarkdownHelper.ToSanitizedHtml(this.Version.Readme);
        }
    }
}
