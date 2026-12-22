// ------------------------------------------------------------------------------------------------
// <copyright file="LicenseBadges.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Common
{
    using BlazorBlueprint.Components;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Displays one or more interactive license badges that open <see cref="TextDialog" /> on click,
    /// or render as navigation links when <see cref="HrefSelector" /> is supplied.
    /// </summary>
    public partial class LicenseBadges : ComponentBase
    {
        /// <summary>
        /// Gets or sets the dialog service used to display the full license text modal.
        /// </summary>
        [Inject]
        public DialogService DialogService { get; set; }

        /// <summary>
        /// Gets or sets the collection of applicable licenses to display.
        /// </summary>
        [Parameter]
        public IReadOnlyList<ILicense> Licenses { get; set; } = [];

        /// <summary>
        /// Gets or sets the fallback text displayed when no licenses are present.
        /// </summary>
        [Parameter]
        public string EmptyText { get; set; } = "None";

        /// <summary>
        /// Gets or sets the CSS classes applied to the badge list container.
        /// </summary>
        [Parameter]
        public string ContainerClass { get; set; } = "flex flex-wrap items-center justify-end gap-1.5";

        /// <summary>
        /// Gets or sets an optional URL selector for each license badge.
        /// When provided, badges render as anchor links instead of buttons opening <see cref="TextDialog" />.
        /// </summary>
        [Parameter]
        public Func<ILicense, string> HrefSelector { get; set; }

        /// <summary>
        /// Opens the <see cref="TextDialog" /> showing the full legal text for the selected <see cref="ILicense" />.
        /// </summary>
        /// <param name="license">The <see cref="ILicense" /> to display.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        public async Task OpenLicenseTextDialog(ILicense license)
        {
            if (license == null)
            {
                return;
            }

            var parameters = new Dictionary<string, object>
            {
                { nameof(TextDialog.Text), license.LicenseText },
                { nameof(TextDialog.AdditionalClasses), "font-mono text-xs" }
            };

            var options = new DialogOpenOptions
            {
                Title = license.Name,
                Description = license.SpdxIdentifier,
                Size = DialogSize.Large
            };

            await this.DialogService.OpenAsync<TextDialog>(parameters, options);
        }
    }
}
