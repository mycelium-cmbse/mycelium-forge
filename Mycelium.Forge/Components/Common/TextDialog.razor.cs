// ------------------------------------------------------------------------------------------------
// <copyright file="TextDialog.razor.cs" company="Starion Group S.A.">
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

    /// <summary>
    /// Represents a reusable modal dialog for displaying read-only plain or monospace text content.
    /// </summary>
    public partial class TextDialog : ComponentBase
    {
        /// <summary>
        /// Gets or sets the cascading dialog reference used to close the dialog.
        /// </summary>
        [CascadingParameter]
        public IDialogReference DialogReference { get; set; }

        /// <summary>
        /// Gets or sets the text content displayed in the dialog.
        /// </summary>
        [Parameter]
        public string Text { get; set; }

        /// <summary>
        /// Gets or sets optional additional CSS classes applied to the scrollable text container.
        /// </summary>
        [Parameter]
        public string AdditionalClasses { get; set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the dialog has text content to render.
        /// </summary>
        public bool HasText => !string.IsNullOrWhiteSpace(this.Text);

        /// <summary>
        /// Closes the text dialog.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        public async Task OnCloseClicked()
        {
            if (this.DialogReference != null)
            {
                await this.DialogReference.CloseAsync(DialogResult.Ok());
            }
        }
    }
}
