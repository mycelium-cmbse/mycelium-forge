// ------------------------------------------------------------------------------------------------
// <copyright file="StringExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Extensions
{
    using System.Text.RegularExpressions;

    /// <summary>
    /// Provides extension methods for string manipulation.
    /// </summary>
    public static partial class StringExtensions
    {
        /// <summary>
        /// Matches word boundaries in PascalCase, camelCase, and acronym identifiers where an underscore should be inserted.
        /// </summary>
        /// <returns>The compiled <see cref="Regex" /> matching snake_case word boundaries.</returns>
        [GeneratedRegex(@"(?<!^)(?:(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z]))", RegexOptions.CultureInvariant)]
        private static partial Regex SnakeCaseBoundaryPattern();

        /// <param name="value">The string value to sanitize.</param>
        extension(string value)
        {
            /// <summary>
            /// Sanitizes the string for logging by removing carriage return and newline characters to prevent log injection.
            /// </summary>
            /// <returns>A log-safe string value, or an empty string if the input is null or empty.</returns>
            public string SanitizeForLog()
            {
                return string.IsNullOrEmpty(value)
                    ? string.Empty
                    : value.Replace("\r", string.Empty).Replace("\n", string.Empty);
            }

            /// <summary>
            /// Converts the first character of the string to lowercase using invariant culture.
            /// </summary>
            /// <returns>The string with its first character converted to lowercase, or an empty string if the input is null or empty.</returns>
            public string ToLowerCaseFirst()
            {
                if (string.IsNullOrEmpty(value))
                {
                    return string.Empty;
                }

                if (value.Length == 1)
                {
                    return char.ToLowerInvariant(value[0]).ToString();
                }

                return char.ToLowerInvariant(value[0]) + value[1..];
            }

            /// <summary>
            /// Splits a display name into first name and last name components on the last space character.
            /// </summary>
            /// <returns>
            /// A tuple containing the first name and last name, or <c>(null, null)</c> if the input is null, empty, or whitespace.
            /// If no space is present, <c>LastName</c> is <see langword="null" />.
            /// </returns>
            public (string FirstName, string LastName) SplitFullName()
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return (null, null);
                }

                var trimmed = value.Trim();
                var lastSpace = trimmed.LastIndexOf(' ');

                return lastSpace < 0
                    ? (trimmed, null)
                    : (trimmed[..lastSpace].TrimEnd(), trimmed[(lastSpace + 1)..]);
            }

            /// <summary>
            /// Converts the string to snake_case (lower-case words separated by underscores).
            /// </summary>
            /// <returns>The snake_case string, or an empty string if the input is null or empty.</returns>
            public string ToSnakeCase()
            {
                return string.IsNullOrEmpty(value) ? string.Empty : SnakeCaseBoundaryPattern().Replace(value, "_").ToLowerInvariant();
            }
        }
    }
}
