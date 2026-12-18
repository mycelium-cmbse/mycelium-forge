// ------------------------------------------------------------------------------------------------
// <copyright file="TagNormalizer.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Helpers
{
    using System;
    using System.Collections.Generic;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Provides normalization, validation, and deduplication helpers for <see cref="ITag" /> names.
    /// </summary>
    public static partial class TagNormalizer
    {
        /// <summary>
        /// The maximum allowed character length for a normalized tag name.
        /// </summary>
        public const int MaxLength = 50;

        /// <summary>
        /// Regular expression matching valid normalized tag names (lowercase ASCII alphanumeric segments separated by single hyphens).
        /// </summary>
        /// <returns>A compiled <see cref="Regex" /> instance.</returns>
        [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.None, 1000)]
        public static partial Regex NormalizedTagFormatRegex();

        /// <summary>
        /// Regular expression matching runs of whitespace, underscore, or hyphen characters to collapse into a single hyphen.
        /// </summary>
        /// <returns>A compiled <see cref="Regex" /> instance.</returns>
        [GeneratedRegex(@"[\s_-]+", RegexOptions.None, 1000)]
        private static partial Regex SeparatorRegex();

        /// <summary>
        /// Normalizes a raw tag string by trimming, lowercasing, collapsing whitespace, underscores, and hyphens into single hyphens, and trimming leading or trailing hyphens.
        /// </summary>
        /// <param name="rawTag">The raw tag string to normalize.</param>
        /// <returns>The normalized tag string, or <see cref="string.Empty" /> when the input is null or whitespace.</returns>
        public static string Normalize(string rawTag)
        {
            if (string.IsNullOrWhiteSpace(rawTag))
            {
                return string.Empty;
            }

            var normalized = rawTag.Trim().ToLowerInvariant();
            return SeparatorRegex().Replace(normalized, "-").Trim('-');
        }

        /// <summary>
        /// Normalizes a search query, treating null or whitespace as an unfiltered query.
        /// </summary>
        /// <param name="query">The raw search query to normalize.</param>
        /// <param name="normalized">The normalized query, or <see cref="string.Empty" /> when the query is null or whitespace.</param>
        /// <returns>
        /// <see langword="true" /> if the query is null, whitespace, or normalizes to a non-empty value; otherwise, <see langword="false" /> when a non-whitespace query contains only separators.
        /// </returns>
        public static bool TryNormalizeQuery(string query, out string normalized)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                normalized = string.Empty;
                return true;
            }

            normalized = Normalize(query);
            return !string.IsNullOrEmpty(normalized);
        }

        /// <summary>
        /// Determines whether an already normalized tag string satisfies length and format constraints.
        /// </summary>
        /// <param name="tag">The normalized tag string to validate.</param>
        /// <returns><see langword="true" /> if the tag is valid; otherwise, <see langword="false" />.</returns>
        public static bool IsValidNormalized(string tag)
        {
            return !string.IsNullOrEmpty(tag) && tag.Length <= MaxLength && NormalizedTagFormatRegex().IsMatch(tag);
        }

        /// <summary>
        /// Normalizes, validates, and deduplicates a sequence of raw tag strings while preserving their first-seen order.
        /// </summary>
        /// <param name="rawTags">The sequence of raw tag strings to process.</param>
        /// <returns>A deduplicated list of valid normalized tag strings in order of appearance.</returns>
        public static List<string> NormalizeAndDeduplicate(IEnumerable<string> rawTags)
        {
            if (rawTags == null)
            {
                return [];
            }

            List<string> result = [];
            HashSet<string> seen = new(StringComparer.Ordinal);

            foreach (var rawTag in rawTags)
            {
                var normalized = Normalize(rawTag);

                if (IsValidNormalized(normalized) && seen.Add(normalized))
                {
                    result.Add(normalized);
                }
            }

            return result;
        }
    }
}
