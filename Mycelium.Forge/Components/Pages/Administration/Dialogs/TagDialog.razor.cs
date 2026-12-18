// ------------------------------------------------------------------------------------------------
// <copyright file="TagDialog.razor.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Components.Pages.Administration.Dialogs
{
    using BlazorBlueprint.Components;

    using ErrorOr;

    using Microsoft.AspNetCore.Components;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Common.Extensions;
    using Mycelium.Forge.Common.Helpers;
    using Mycelium.Forge.Models.DialogResults;
    using Mycelium.Forge.Services;

    /// <summary>
    /// Dialog component allowing administrators to create or rename a registry tag.
    /// </summary>
    public partial class TagDialog : ComponentBase
    {
        /// <summary>
        /// Gets or sets the dialog reference provided by <see cref="DialogService" />.
        /// </summary>
        [CascadingParameter]
        public IDialogReference DialogReference { get; set; }

        /// <summary>
        /// Gets or sets the tag to rename, or <see langword="null" /> when creating a new tag.
        /// </summary>
        [Parameter]
        public Tag Tag { get; set; }

        /// <summary>
        /// Gets or sets the submit callback invoked with the normalized tag name and curated flag when the user saves.
        /// </summary>
        [Parameter]
        [EditorRequired]
        public Func<TagDialogResult, Task<ErrorOr<Success>>> OnSubmit { get; set; }

        /// <summary>
        /// Gets or sets the event callback invoked when the dialog is cancelled.
        /// </summary>
        [Parameter]
        public EventCallback OnCancel { get; set; }

        /// <summary>
        /// Gets the validation manager instance handling field validation state.
        /// </summary>
        public ValidationManager ValidationManager { get; } = new();

        /// <summary>
        /// Gets the raw tag name currently entered by the user.
        /// </summary>
        public string RawTagName { get; private set; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether a newly created tag should be marked as curated.
        /// </summary>
        public bool IsCurated { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the dialog is currently submitting its result.
        /// </summary>
        public bool IsSaving { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the dialog is creating a new tag.
        /// </summary>
        public bool IsCreateMode => this.Tag == null;

        /// <summary>
        /// Gets the label displayed on the primary submit button.
        /// </summary>
        public string SubmitButtonText => this.IsCreateMode ? "Add tag" : "Save tag";

        /// <summary>
        /// Initializes the working tag name from <see cref="Tag" /> when renaming.
        /// </summary>
        protected override void OnInitialized()
        {
            base.OnInitialized();
            this.RawTagName = this.Tag?.Name ?? string.Empty;
        }

        /// <summary>
        /// Handles changes to the tag name input value.
        /// </summary>
        /// <param name="value">The new raw tag name value.</param>
        private void OnTagNameChanged(string value)
        {
            this.RawTagName = value ?? string.Empty;
            this.ValidationManager.ClearError(nameof(this.RawTagName));
        }

        /// <summary>
        /// Handles changes to the curated checkbox value.
        /// </summary>
        /// <param name="isChecked">Whether the new tag should be marked as curated.</param>
        private void OnCuratedChanged(bool isChecked)
        {
            this.IsCurated = isChecked;
        }

        /// <summary>
        /// Handles the cancel button click event, invoking <see cref="OnCancel" /> and cancelling the dialog.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OnCancelClicked()
        {
            await this.OnCancel.InvokeAsync();

            if (this.DialogReference != null)
            {
                await this.DialogReference.CancelAsync();
            }
        }

        /// <summary>
        /// Normalizes and validates the tag name, invokes <see cref="OnSubmit" /> when changed, and closes the dialog.
        /// </summary>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        private async Task OnSaveClicked()
        {
            var normalized = TagNormalizer.Normalize(this.RawTagName);
            var isValid = this.ValidationManager.Check(nameof(this.RawTagName), TagNormalizer.IsValidNormalized(normalized), $"Tag name must be 1–{TagNormalizer.MaxLength} characters and contain only lowercase ASCII letters, digits, and single hyphens.").IsValid;

            if (!isValid)
            {
                return;
            }

            var isUnchanged = this.Tag != null && string.Equals(this.Tag.Name, normalized, StringComparison.Ordinal);

            if (!isUnchanged && this.OnSubmit != null)
            {
                this.IsSaving = true;

                try
                {
                    var submitResult = await this.OnSubmit.Invoke(new TagDialogResult(normalized, this.IsCurated));

                    if (submitResult.IsError)
                    {
                        var errorMessage = submitResult.Errors.ToJoinedDescriptions();
                        this.ValidationManager.Check(nameof(this.RawTagName), false, string.IsNullOrWhiteSpace(errorMessage) ? "Failed to save tag. Please try again." : errorMessage);
                        return;
                    }
                }
                finally
                {
                    this.IsSaving = false;
                }
            }

            if (this.DialogReference != null)
            {
                await this.DialogReference.CloseAsync(DialogResult.Ok());
            }
        }
    }
}
