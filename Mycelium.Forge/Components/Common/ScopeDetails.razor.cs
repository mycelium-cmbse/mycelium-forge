// ------------------------------------------------------------------------------------------------
// <copyright file="ScopeDetails.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Common
{
    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.ViewModels.Rows;

    /// <summary>
    /// Shared publisher profile and owned packages view for accounts and organizations.
    /// </summary>
    public partial class ScopeDetails : ComponentBase
    {
        /// <summary>
        /// Gets or sets the owning publisher scope (<see cref="IAccount" /> or <see cref="IOrganization" />).
        /// </summary>
        [Parameter]
        [EditorRequired]
        public IScope Scope { get; set; }

        /// <summary>
        /// Gets or sets the collection of package rows published by the scope.
        /// </summary>
        [Parameter]
        public IReadOnlyList<PackageRowViewModel> Packages { get; set; } = [];

        /// <summary>
        /// Gets or sets the formatted primary address (locality and country) to display for the scope.
        /// </summary>
        [Parameter]
        public string Address { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets a value indicating whether the settings navigation button should be rendered.
        /// </summary>
        [Parameter]
        public bool ShowSettingsButton { get; set; }

        /// <summary>
        /// Gets a value indicating whether an address line is available for the scope header.
        /// </summary>
        private bool HasAddress => !string.IsNullOrWhiteSpace(this.Address);

        /// <summary>
        /// Gets a value indicating whether a website link is available for the scope header.
        /// </summary>
        private bool HasWebsite => !string.IsNullOrWhiteSpace(this.Scope.Website);

        /// <summary>
        /// Resolves the settings page URL for the current scope.
        /// </summary>
        /// <returns>The formatted settings route path.</returns>
        private string GetSettingsHref()
        {
            return this.Scope is IAccount
                ? PageRoutes.AccountSettings
                : PageRoutes.GetOrganizationSettingsRoute(this.Scope.ShortName);
        }

        /// <summary>
        /// Formats the package count and membership year summary line for the scope header.
        /// </summary>
        /// <returns>A formatted summary string.</returns>
        private string GetPackageSummaryText()
        {
            return $"{"package".ToQuantity(this.Packages.Count)} · member since {this.Scope.CreatedAt.Year}";
        }
    }
}
