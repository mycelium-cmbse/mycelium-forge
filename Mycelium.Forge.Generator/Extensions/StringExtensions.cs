// ------------------------------------------------------------------------------------------------
// <copyright file="StringExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Extensions
{
    using System.Text.RegularExpressions;

    /// <summary>
    /// Extension methods for the <see cref="string" /> type.
    /// </summary>
    public static partial class StringExtensions
    {
        /// <param name="text">The input text to normalize.</param>
        extension(string text)
        {
            /// <summary>
            /// Normalizes all line endings in the specified text to CRLF (<c>\r\n</c>).
            /// </summary>
            /// <returns>The text with normalized line endings.</returns>
            public string NormalizeLineEndings()
            {
                if (string.IsNullOrEmpty(text))
                {
                    return string.Empty;
                }

                var normalized = text.Replace("\r\n", "\n").Replace("\r", "\n");
                return normalized.Replace("\n", "\r\n");
            }

            /// <summary>
            /// Converts the specified text to snake_case (lower-case words separated by underscores).
            /// </summary>
            /// <returns>The snake_case text, or an empty string if the input is null or empty.</returns>
            public string ToSnakeCase()
            {
                return string.IsNullOrEmpty(text)
                    ? string.Empty
                    : SnakeCaseBoundaryPattern().Replace(text, "_").ToLowerInvariant();
            }
        }

        /// <summary>
        /// Matches word boundaries in PascalCase, camelCase, and acronym identifiers where an underscore should be inserted.
        /// </summary>
        /// <returns>The compiled <see cref="Regex" /> matching snake_case word boundaries.</returns>
        [GeneratedRegex(@"(?<!^)(?:(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z]))", RegexOptions.CultureInvariant)]
        private static partial Regex SnakeCaseBoundaryPattern();
    }
}
