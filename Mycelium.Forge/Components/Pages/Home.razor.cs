// ------------------------------------------------------------------------------------------------
// <copyright file="Home.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages
{
    using Mycelium.Forge.ViewModels.Home;

    /// <summary>
    /// Represents the home landing page of the Mycelium Forge registry.
    /// </summary>
    public partial class Home : ViewModelComponent<IHomeViewModel>
    {
        /// <summary>
        /// Initializes the component lifecycle and populates the view model state.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        protected override async Task OnInitializedAsync()
        {
            await base.OnInitializedAsync();
            await this.ViewModel.InitializeViewModel();
        }
    }
}
