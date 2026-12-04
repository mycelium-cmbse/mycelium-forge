// ------------------------------------------------------------------------------------------------
// <copyright file="StringExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    /// <summary>
    /// Provides extension methods for string manipulation.
    /// </summary>
    public static class StringExtensions
    {
        /// <param name="value">The string value to convert.</param>
        extension(string value)
        {
            /// <summary>
            /// Converts the first character of the string to uppercase and the remaining characters to lowercase.
            /// </summary>
            /// <returns>The converted string with uppercase characters, or an empty string if the input is null or empty.</returns>
            public string ToUpperCaseFirst()
            {
                if (string.IsNullOrEmpty(value))
                {
                    return string.Empty;
                }

                if (value.Length == 1)
                {
                    return char.ToUpperInvariant(value[0]).ToString();
                }

                return char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
            }

            /// <summary>
            /// Computes the uppercase initials from a string of words separated by whitespace.
            /// </summary>
            /// <returns>
            /// The uppercase initials extracted from the words, or an empty string if the input is null or whitespace.
            /// </returns>
            public string GetInitials()
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return string.Empty;
                }

                var parts = value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (parts.Length == 1)
                {
                    return parts[0].Length >= 2
                        ? parts[0][..2].ToUpperInvariant()
                        : parts[0].ToUpperInvariant();
                }

                return $"{parts[0][0]}{parts[^1][0]}".ToUpperInvariant();
            }

            /// <summary>
            /// Cleans the specified scope string by trimming whitespace, removing leading '@' characters, and converting to lowercase.
            /// </summary>
            /// <returns>The sanitized scope string, or an empty string if the input is null or whitespace.</returns>
            public string CleanScope()
            {
                return (value ?? string.Empty).Trim().TrimStart('@').ToLowerInvariant();
            }

            /// <summary>
            /// Converts the specified name string into a lowercase short name slug with spaces replaced by hyphens.
            /// </summary>
            /// <returns>The normalized short name string.</returns>
            public string ToShortName()
            {
                return (value ?? string.Empty).Trim().Replace(' ', '-').ToLowerInvariant();
            }

            /// <summary>
            /// Formats a quantity count with the string as singular or plural.
            /// </summary>
            /// <param name="count">The quantity count.</param>
            /// <param name="plural">The optional custom plural form. If null, the singular string with an appended 's' is used.</param>
            /// <param name="includeCount">Whether to prepend the count number to the result string.</param>
            /// <returns>A formatted quantity string.</returns>
            public string ToQuantity(int count, string plural = null, bool includeCount = true)
            {
                var noun = count == 1 ? value : plural ?? $"{value}s";
                return includeCount ? $"{count} {noun}" : noun;
            }

            /// <summary>
            /// Normalizes and validates a relative archive entry path, rejecting directory traversal segments.
            /// </summary>
            /// <returns>
            /// The normalized relative path, or <see cref="string.Empty" /> when the path is empty or contains traversal
            /// segments.
            /// </returns>
            public string NormalizeArchiveEntryPath()
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return string.Empty;
                }

                var normalized = value.Replace('\\', '/').TrimStart('/');
                var segments = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries);

                if (segments.Length == 0 || Array.Exists(segments, segment => segment is "." or ".."))
                {
                    return string.Empty;
                }

                return string.Join('/', segments);
            }

            /// <summary>
            /// Determines whether a raw archive entry path represents a directory placeholder entry.
            /// </summary>
            /// <returns><see langword="true" /> if the path ends with a directory separator; otherwise <see langword="false" />.</returns>
            public bool IsArchiveDirectoryEntry()
            {
                return !string.IsNullOrEmpty(value) && (value.EndsWith('/') || value.EndsWith('\\'));
            }
        }
    }
}
