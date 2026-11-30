// ------------------------------------------------------------------------------------------------
// <copyright file="MarkdownHelper.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    using Ganss.Xss;

    using Markdig;

    using Microsoft.AspNetCore.Components;

    /// <summary>
    /// Provides helper methods for converting Markdown content into sanitized HTML markup.
    /// </summary>
    public static class MarkdownHelper
    {
        /// <summary>
        /// The shared Markdig pipeline supporting CommonMark and GitHub-style extensions.
        /// </summary>
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().Build();

        /// <summary>
        /// The shared HTML sanitizer used to strip unsafe markup from rendered Markdown.
        /// </summary>
        private static readonly HtmlSanitizer Sanitizer = new();

        /// <summary>
        /// Converts the specified Markdown text into sanitized <see cref="MarkupString" /> HTML.
        /// </summary>
        /// <param name="markdown">The raw Markdown text.</param>
        /// <returns>The sanitized HTML markup, or an empty markup string when the input is blank.</returns>
        public static MarkupString ToSanitizedHtml(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown))
            {
                return new MarkupString(string.Empty);
            }

            var html = Markdown.ToHtml(markdown, Pipeline);
            var sanitizedHtml = Sanitizer.Sanitize(html);

            return new MarkupString(sanitizedHtml);
        }
    }
}
