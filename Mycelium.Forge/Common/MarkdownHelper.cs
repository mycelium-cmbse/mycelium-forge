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
        /// The shared Markdig pipeline supporting CommonMark and GitHub-style extensions with raw HTML disabled.
        /// </summary>
        private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UseAdvancedExtensions().DisableHtml().Build();

        /// <summary>
        /// The shared HTML sanitizer used to strip unsafe markup from rendered Markdown.
        /// </summary>
        private static readonly HtmlSanitizer Sanitizer = CreateSanitizer();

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

        /// <summary>
        /// Creates an <see cref="HtmlSanitizer" /> configured with a strict allow-list limited to Markdown-produced markup.
        /// </summary>
        /// <returns>The configured <see cref="HtmlSanitizer" /> instance.</returns>
        private static HtmlSanitizer CreateSanitizer()
        {
            var sanitizer = new HtmlSanitizer();

            sanitizer.AllowedTags.Clear();
            sanitizer.AllowedTags.UnionWith(["a", "blockquote", "br", "code", "dd", "del", "dl", "dt", "em", "figcaption", "figure", "h1", "h2", "h3", "h4", "h5", "h6", "hr", "img", "ins", "li", "mark", "ol", "p", "pre", "strong", "sub", "sup", "table", "tbody", "td", "th", "thead", "tr", "ul"]);

            sanitizer.AllowedAttributes.Clear();
            sanitizer.AllowedAttributes.UnionWith(["alt", "colspan", "href", "rowspan", "src", "start", "title"]);

            sanitizer.AllowedSchemes.Clear();
            sanitizer.AllowedSchemes.UnionWith(["http", "https"]);

            sanitizer.AllowedCssProperties.Clear();
            sanitizer.AllowedAtRules.Clear();
            sanitizer.AllowDataAttributes = false;

            return sanitizer;
        }
    }
}
