// ------------------------------------------------------------------------------------------------
// <copyright file="PackageDetails.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.PackageDetails
{
    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.Common;
    using Mycelium.Forge.ViewModels.PackageDetails;

    /// <summary>
    /// Represents the package details and release overview page for Mycelium Forge packages.
    /// </summary>
    public partial class PackageDetails : ComponentBase
    {
        /// <summary>
        /// Gets or sets the navigation manager used for URI navigation.
        /// </summary>
        [Inject]
        public NavigationManager NavigationManager { get; set; }

        /// <summary>
        /// Gets or sets the scope segment supplied from the URL route.
        /// </summary>
        [Parameter]
        public string Scope { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the package short name supplied from the URL route.
        /// </summary>
        [Parameter]
        public string PackageShortname { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the content tab supplied from the URL route.
        /// </summary>
        [Parameter]
        public string Tab { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the view model for the package details page.
        /// </summary>
        [Inject]
        public IPackageDetailsViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets the available package content tabs.
        /// </summary>
        public IReadOnlyList<string> ContentTabs { get; } =
        [
            PackageTabConstants.Overview,
            PackageTabConstants.Contents,
            PackageTabConstants.Dependencies,
            PackageTabConstants.Dependents,
            PackageTabConstants.Versions,
            PackageTabConstants.Validation,
            PackageTabConstants.Licenses
        ];

        /// <summary>
        /// Gets or sets the currently selected content section tab.
        /// </summary>
        public string SelectedContentTab { get; set; } = PackageTabConstants.Overview;

        /// <summary>
        /// Gets a value indicating whether the current user can access the package settings page.
        /// </summary>
        private bool CanAccessSettings => this.ViewModel.IsUserAdmin || this.ViewModel.CanManageVersions || this.ViewModel.CanManagePackageTeam;

        /// <summary>
        /// Gets a value indicating whether the package defines any external links.
        /// </summary>
        private bool HasExternalLinks => !string.IsNullOrWhiteSpace(this.ViewModel.Package.HomepageUrl) || !string.IsNullOrWhiteSpace(this.ViewModel.Package.DocumentationUrl) || !string.IsNullOrWhiteSpace(this.ViewModel.Package.RepositoryUrl);

        /// <summary>
        /// Selects a main content navigation tab and navigates to its route.
        /// </summary>
        /// <param name="tab">The name of the content tab.</param>
        public void SelectContentTab(string tab)
        {
            this.SelectedContentTab = tab;
            var targetRoute = PageRoutes.GetPackageRoute(this.Scope, this.PackageShortname, tab);
            this.NavigationManager.NavigateTo(targetRoute);
        }

        /// <summary>
        /// Gets the CSS classes for a content section tab trigger.
        /// </summary>
        /// <param name="tab">The content section tab name.</param>
        /// <returns>The computed CSS class string.</returns>
        public string GetContentTabClass(string tab)
        {
            const string baseClass = "h-full px-4 rounded-md text-sm leading-xs transition-colors whitespace-nowrap cursor-pointer inline-flex items-center justify-center";

            return string.Equals(this.SelectedContentTab, tab, StringComparison.OrdinalIgnoreCase)
                ? $"{baseClass} bg-primary/10 text-primary font-semibold"
                : $"{baseClass} text-muted-foreground hover:text-foreground hover:bg-muted/50 font-medium";
        }

        /// <summary>
        /// Computes the route URL pointing to the licenses tab anchored at the specified license.
        /// </summary>
        /// <param name="license">The <see cref="ILicense" /> to link to.</param>
        /// <returns>The package licenses tab route with the license SPDX anchor.</returns>
        public string GetLicenseHref(ILicense license)
        {
            return PageRoutes.GetPackageRoute(this.ViewModel.Owner.ShortName, this.ViewModel.Package.ShortName, PackageTabConstants.Licenses, license.SpdxIdentifier);
        }

        /// <summary>
        /// Computes the formatted summary of applicable SPDX license identifiers for the current release.
        /// </summary>
        /// <returns>The joined SPDX identifiers, or "No license" when none are declared.</returns>
        public string GetLicenseSummary()
        {
            return this.ViewModel.ApplicableLicenses.Count > 0
                ? string.Join(", ", this.ViewModel.ApplicableLicenses.Select(license => license.SpdxIdentifier))
                : "No license";
        }

        /// <summary>
        /// Computes the formatted quality score summary string from the quality checks (e.g., "5/5 checks").
        /// </summary>
        /// <returns>The formatted quality score string.</returns>
        public string GetQualityScore()
        {
            if (this.ViewModel.QualityChecks.Count == 0)
            {
                return string.Empty;
            }

            var passedCount = this.ViewModel.QualityChecks.Count(check => check.Passed);
            return $"{passedCount}/{this.ViewModel.QualityChecks.Count} checks";
        }

        /// <summary>
        /// Computes the relative time ago string for the package publication.
        /// </summary>
        /// <returns>A human-readable relative time string.</returns>
        public string GetPublishedAgo()
        {
            return this.ViewModel.CurrentVersion.PublicationDate.ToTimeAgo();
        }

        /// <summary>
        /// Computes the lifecycle release status label for the package.
        /// </summary>
        /// <returns>A string indicating the release status label.</returns>
        public string GetReleaseStatus()
        {
            return !this.ViewModel.CurrentVersion.Listed ? "Deprecated" : "Latest stable";
        }

        /// <summary>
        /// Computes the canonical Package URL (purl) identifier.
        /// </summary>
        /// <returns>The resolved package URL string.</returns>
        public string GetPackageUrl()
        {
            return InstallCommandHelper.GeneratePurl(this.ViewModel.Owner.ShortName, this.ViewModel.Package.ShortName, this.ViewModel.CurrentVersion.GetVersion());
        }

        /// <summary>
        /// Method invoked when the component is ready to start, having received its
        /// initial parameters from its parent in the render tree.
        /// Override this method if you will perform an asynchronous operation and
        /// want the component to refresh when that operation is completed.
        /// </summary>
        /// <returns>A <see cref="T:System.Threading.Tasks.Task" /> representing any asynchronous operation.</returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();

            if (string.IsNullOrEmpty(this.Scope) || string.IsNullOrEmpty(this.PackageShortname))
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(this.Tab) && this.ContentTabs.Contains(this.Tab.ToLowerInvariant()))
            {
                this.SelectedContentTab = this.Tab.ToLowerInvariant();
            }
            else
            {
                this.SelectedContentTab = PackageTabConstants.Overview;
            }

            await this.ViewModel.InitializeViewModel(this.PackageShortname, this.Scope, this.SelectedContentTab);
        }

        /// <summary>
        /// Formats an external URL for compact display by removing its scheme and trailing slashes.
        /// </summary>
        /// <param name="url">The raw external URL.</param>
        /// <returns>The compact display URL string.</returns>
        private static string GetDisplayUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return string.Empty;
            }

            var trimmedUrl = url.Trim();

            if (!Uri.TryCreate(trimmedUrl, UriKind.Absolute, out var uri))
            {
                return trimmedUrl.TrimEnd('/');
            }

            var withoutScheme = $"{uri.Authority}{uri.PathAndQuery}{uri.Fragment}";
            return withoutScheme.TrimEnd('/');
        }

        /// <summary>
        /// Gets the concrete package version DTOs for the interactive versions tab.
        /// </summary>
        /// <returns>A list of <see cref="PackageVersion" /> instances.</returns>
        private List<PackageVersion> GetPackageVersions()
        {
            return this.ViewModel.Versions.OfType<PackageVersion>().ToList();
        }

        /// <summary>
        /// Collects the configured external links for the package in display order.
        /// </summary>
        /// <returns>A read-only list of link labels and target URLs.</returns>
        private List<(string Label, string Url)> GetExternalLinks()
        {
            var links = new List<(string Label, string Url)>();

            if (!string.IsNullOrWhiteSpace(this.ViewModel.Package.HomepageUrl))
            {
                links.Add(("Homepage", this.ViewModel.Package.HomepageUrl));
            }

            if (!string.IsNullOrWhiteSpace(this.ViewModel.Package.DocumentationUrl))
            {
                links.Add(("Documentation", this.ViewModel.Package.DocumentationUrl));
            }

            if (!string.IsNullOrWhiteSpace(this.ViewModel.Package.RepositoryUrl))
            {
                links.Add(("Repository", this.ViewModel.Package.RepositoryUrl));
            }

            return links;
        }

        /// <summary>
        /// Gets the breadcrumb navigation items for the package details page.
        /// </summary>
        /// <returns>A collection of <see cref="BreadcrumbItem" /> entries representing the trail.</returns>
        private IEnumerable<BreadcrumbItem> GetBreadcrumbItems()
        {
            return
            [
                new BreadcrumbItem
                {
                    Name = "Search",
                    Link = PageRoutes.Packages
                },
                new BreadcrumbItem
                {
                    Name = $"@{this.ViewModel.Owner.ShortName}",
                    Link = PageRoutes.GetScopeRoute(this.ViewModel.Owner)
                },
                new BreadcrumbItem
                {
                    Name = this.ViewModel.Package.ShortName
                }
            ];
        }
    }
}
