// ------------------------------------------------------------------------------------------------
// <copyright file="Administration.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.Administration
{
    using Microsoft.AspNetCore.Components;
    using Microsoft.AspNetCore.Components.Routing;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Enums;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Models.Admin;
    using Mycelium.Forge.Models.Common;
    using Mycelium.Forge.ViewModels.AdminAccounts;
    using Mycelium.Forge.ViewModels.Administration;

    /// <summary>
    /// Code-behind logic for the installation administration accounts and tags management page.
    /// </summary>
    public partial class Administration : DisposableComponent
    {
        /// <summary>
        /// Characters that terminate the route path portion of a URI.
        /// </summary>
        private static readonly char[] PathTerminators = ['?', '#'];

        /// <summary>
        /// Tracks whether the accounts view model has been initialized.
        /// </summary>
        private bool isAccountsInitialized;

        /// <summary>
        /// Tracks whether the tags view model has been initialized.
        /// </summary>
        private bool isTagsInitialized;

        /// <summary>
        /// Gets the available status filter options.
        /// </summary>
        public static IReadOnlyList<string> StatusFilterOptions { get; } =
        [
            AdminAccountsViewModel.AllStatusFilter,
            nameof(ScopeStatusKind.ACTIVE).ToUpperCaseFirst(),
            nameof(ScopeStatusKind.DEACTIVATED).ToUpperCaseFirst()
        ];

        /// <summary>
        /// Gets the available verification filter options.
        /// </summary>
        public static IReadOnlyList<VerificationFilterOption> VerificationFilterOptions { get; } =
        [
            VerificationFilterOption.All,
            VerificationFilterOption.Verified,
            VerificationFilterOption.Pending
        ];

        /// <summary>
        /// Gets or sets the navigation manager used to determine the active administration tab.
        /// </summary>
        [Inject]
        public NavigationManager NavigationManager { get; set; }

        /// <summary>
        /// Gets or sets the view model managing installation administration accounts state.
        /// </summary>
        [Inject]
        public IAdminAccountsViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets or sets the view model managing registry tags and curation state.
        /// </summary>
        [Inject]
        public ITagsManagerViewModel TagsManagerViewModel { get; set; }

        /// <summary>
        /// Gets a value indicating whether the Tags administration tab is currently active.
        /// </summary>
        public bool IsTagsTab { get; private set; }

        /// <summary>
        /// Gets or sets the search filter query string.
        /// </summary>
        public string SearchQuery { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the selected account status filter.
        /// </summary>
        public string SelectedStatusFilter { get; set; } = AdminAccountsViewModel.AllStatusFilter;

        /// <summary>
        /// Gets or sets the selected verification status filter.
        /// </summary>
        public VerificationFilterOption SelectedVerificationFilter { get; set; } = VerificationFilterOption.All;

        /// <summary>
        /// Handles opening the contextual options menu for the specified account.
        /// </summary>
        /// <param name="account">The <see cref="AdminAccountModel" /> instance whose menu was triggered.</param>
        public static void OnAccountMenu(AdminAccountModel account)
        {
            // Contextual menu action placeholder.
        }

        /// <summary>
        /// Handles search input query changes and triggers account filtering.
        /// </summary>
        /// <param name="query">The new search query value.</param>
        public void OnSearchInputChanged(string query)
        {
            this.SearchQuery = query ?? string.Empty;
            this.ViewModel.ApplyFilters(this.SearchQuery, this.SelectedStatusFilter, this.SelectedVerificationFilter);
        }

        /// <summary>
        /// Handles status filter dropdown selection changes.
        /// </summary>
        /// <param name="status">The selected status filter.</param>
        public void OnStatusFilterChanged(string status)
        {
            this.SelectedStatusFilter = status ?? AdminAccountsViewModel.AllStatusFilter;
            this.ViewModel.ApplyFilters(this.SearchQuery, this.SelectedStatusFilter, this.SelectedVerificationFilter);
        }

        /// <summary>
        /// Handles verification status filter dropdown selection changes.
        /// </summary>
        /// <param name="verification">The selected verification status filter.</param>
        public void OnVerificationFilterChanged(VerificationFilterOption verification)
        {
            this.SelectedVerificationFilter = verification;
            this.ViewModel.ApplyFilters(this.SearchQuery, this.SelectedStatusFilter, this.SelectedVerificationFilter);
        }

        /// <summary>
        /// Handles initiating an account ownership transfer action.
        /// </summary>
        public void OnTransfer()
        {
            this.ViewModel.TransferOwnership();
        }

        /// <summary>
        /// Switches to the specified administration tab and navigates to its route.
        /// </summary>
        /// <param name="isTagsTab"><see langword="true" /> to switch to the Tags tab; <see langword="false" /> for Accounts.</param>
        public void SelectTab(bool isTagsTab)
        {
            var targetRoute = isTagsTab ? PageRoutes.AdminTags : PageRoutes.Accounts;
            this.NavigationManager.NavigateTo(targetRoute);
        }

        /// <summary>
        /// Computes the human-readable summary count text for the accounts list.
        /// </summary>
        /// <returns>A formatted string indicating the number of accounts.</returns>
        public string GetAccountsCountText()
        {
            var count = this.ViewModel.FilteredAccounts.Count;
            return count == 1 ? "1 account" : $"{count} accounts";
        }

        /// <summary>
        /// Gets the page and heading title for the currently active administration tab.
        /// </summary>
        /// <returns><c>"Tags"</c> when the Tags tab is active; otherwise, <c>"Accounts"</c>.</returns>
        public string GetPageTitle()
        {
            return this.IsTagsTab ? "Tags" : "Accounts";
        }

        /// <summary>
        /// Gets the CSS classes for an installation administration tab link.
        /// </summary>
        /// <param name="isTagsTab">Whether the tab link represents the Tags tab.</param>
        /// <returns>The computed CSS class string.</returns>
        public string GetTabClass(bool isTagsTab)
        {
            const string baseClass = "h-full px-4 rounded-md text-sm leading-xs transition-colors whitespace-nowrap cursor-pointer inline-flex items-center justify-center";

            return this.IsTagsTab == isTagsTab
                ? $"{baseClass} bg-primary/10 text-primary font-semibold"
                : $"{baseClass} text-muted-foreground hover:text-foreground hover:bg-muted/50 font-medium";
        }

        /// <summary>
        /// Subscribes to location changes and initializes the active administration tab asynchronously.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous initialization.</returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            this.NavigationManager.LocationChanged += this.OnLocationChanged;
            await this.SyncActiveTabAsync();
        }

        /// <summary>
        /// Unsubscribes from navigation location changes when the component is disposed.
        /// </summary>
        /// <param name="disposing"><see langword="true" /> when releasing managed resources.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.NavigationManager.LocationChanged -= this.OnLocationChanged;
            }

            base.Dispose(disposing);
        }

        /// <summary>
        /// Handles navigation location change events by synchronizing the active tab and refreshing the UI.
        /// </summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The location changed event arguments.</param>
        private void OnLocationChanged(object sender, LocationChangedEventArgs args)
        {
            this.InvokeAsync(async () =>
            {
                if (await this.SyncActiveTabAsync())
                {
                    this.StateHasChanged();
                }
            });
        }

        /// <summary>
        /// Updates <see cref="IsTagsTab" /> from the current URI and lazily initializes the active tab view model when needed.
        /// </summary>
        /// <returns><see langword="true" /> if the current route matched an administration tab; otherwise, <see langword="false" />.</returns>
        private async Task<bool> SyncActiveTabAsync()
        {
            var relativePath = this.GetNormalizedRelativePath();
            var isTagsRoute = string.Equals(relativePath, PageRoutes.AdminTags, StringComparison.OrdinalIgnoreCase);
            var isAccountsRoute = string.Equals(relativePath, PageRoutes.Accounts, StringComparison.OrdinalIgnoreCase);

            if (!isTagsRoute && !isAccountsRoute)
            {
                return false;
            }

            this.IsTagsTab = isTagsRoute;

            if (!this.IsTagsTab && !this.isAccountsInitialized)
            {
                this.ViewModel.InitializeViewModel(this.SearchQuery, this.SelectedStatusFilter, this.SelectedVerificationFilter);
                this.isAccountsInitialized = true;
            }
            else if (this.IsTagsTab && !this.isTagsInitialized)
            {
                this.isTagsInitialized = true;
                await this.TagsManagerViewModel.InitializeViewModel();
            }

            return true;
        }

        /// <summary>
        /// Computes the normalized base-relative path without query strings, fragments, or trailing slashes.
        /// </summary>
        /// <returns>The normalized relative path starting with a leading slash.</returns>
        private string GetNormalizedRelativePath()
        {
            return "/" + this.NavigationManager.ToBaseRelativePath(this.NavigationManager.Uri).Split(PathTerminators)[0].Trim('/');
        }

        /// <summary>
        /// Gets the breadcrumb navigation items for the active administration tab.
        /// </summary>
        /// <returns>A collection of <see cref="BreadcrumbItem" /> entries representing the trail.</returns>
        private IEnumerable<BreadcrumbItem> GetBreadcrumbItems()
        {
            return
            [
                new BreadcrumbItem
                {
                    Name = "Installation",
                    Link = PageRoutes.Documentation.Overview
                },
                new BreadcrumbItem
                {
                    Name = this.GetPageTitle()
                }
            ];
        }
    }
}
