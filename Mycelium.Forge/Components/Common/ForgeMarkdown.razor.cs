// ------------------------------------------------------------------------------------------------
// <copyright file="ForgeMarkdown.razor.cs" company="Starion Group S.A.">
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

    /// <summary>
    /// Renders sanitized Markdown content with standard Forge typography utility classes.
    /// </summary>
    public partial class ForgeMarkdown : ComponentBase
    {
        /// <summary>
        /// The base CSS classes applied to the Markdown container.
        /// </summary>
        private const string BaseCssClass = "forge-markdown text-sm leading-base text-foreground-muted break-words";

        /// <summary>
        /// Gets or sets the raw Markdown content to render.
        /// </summary>
        [Parameter]
        public string Content { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets optional custom CSS classes applied to the container.
        /// </summary>
        [Parameter]
        public string Class { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets optional custom attributes applied to the container element.
        /// </summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public Dictionary<string, object> AdditionalAttributes { get; set; } = new();

        /// <summary>
        /// Gets a value indicating whether non-empty Markdown content has been provided.
        /// </summary>
        private bool HasContent => !string.IsNullOrWhiteSpace(this.Content);

        /// <summary>
        /// Gets the sanitized HTML markup converted from the Markdown content.
        /// </summary>
        private MarkupString RenderedHtml => MarkdownHelper.ToSanitizedHtml(this.Content);

        /// <summary>
        /// Gets the combined CSS classes for the Markdown container element.
        /// </summary>
        private string ComputedClass => string.IsNullOrWhiteSpace(this.Class) ? BaseCssClass : $"{BaseCssClass} {this.Class}";
    }
}
