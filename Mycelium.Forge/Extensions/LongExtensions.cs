// ------------------------------------------------------------------------------------------------
// <copyright file="LongExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using System.Globalization;

    /// <summary>
    /// Provides extension methods for 64-bit integer values.
    /// </summary>
    public static class LongExtensions
    {
        /// <summary>
        /// The number of bytes in one kilobyte.
        /// </summary>
        private const long BytesPerKilobyte = 1024L;

        /// <summary>
        /// The number of bytes in one megabyte.
        /// </summary>
        private const long BytesPerMegabyte = 1024L * 1024L;

        /// <summary>
        /// The number of bytes in one gigabyte.
        /// </summary>
        private const long BytesPerGigabyte = 1024L * 1024L * 1024L;

        /// <param name="value">The 64-bit integer value representing a size in bytes or megabytes.</param>
        extension(long value)
        {
            /// <summary>
            /// Converts a size in megabytes to bytes.
            /// </summary>
            /// <returns>The equivalent size in bytes.</returns>
            public long MegabytesToBytes()
            {
                return value * BytesPerMegabyte;
            }

            /// <summary>
            /// Converts a size in bytes to megabytes.
            /// </summary>
            /// <returns>The equivalent size in megabytes.</returns>
            public double BytesToMegabytes()
            {
                return value / (double)BytesPerMegabyte;
            }

            /// <summary>
            /// Formats binary byte length into a human-readable file size string (e.g., B, KB, MB, GB).
            /// </summary>
            /// <returns>A formatted string indicating the file size.</returns>
            public string FormatFileSize()
            {
                return value switch
                {
                    >= BytesPerGigabyte => string.Format(CultureInfo.InvariantCulture, "{0:0.#} GB", value / (double)BytesPerGigabyte),
                    >= BytesPerMegabyte => string.Format(CultureInfo.InvariantCulture, "{0:0.#} MB", value.BytesToMegabytes()),
                    >= BytesPerKilobyte => string.Format(CultureInfo.InvariantCulture, "{0:0.#} KB", value / (double)BytesPerKilobyte),
                    _ => $"{value} B"
                };
            }
        }
    }
}
