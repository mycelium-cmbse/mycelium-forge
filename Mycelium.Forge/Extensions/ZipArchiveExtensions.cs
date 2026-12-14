// ------------------------------------------------------------------------------------------------
// <copyright file="ZipArchiveExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using System.IO.Compression;

    /// <summary>
    /// Provides extension methods for searching entries inside <see cref="ZipArchive" /> instances.
    /// </summary>
    public static class ZipArchiveExtensions
    {
        /// <param name="archive">The <see cref="ZipArchive" /> to search.</param>
        extension(ZipArchive archive)
        {
            /// <summary>
            /// Finds the first non-directory <see cref="ZipArchiveEntry" /> matching the specified normalized entry path.
            /// </summary>
            /// <param name="normalizedEntryPath">The normalized relative path of the entry inside the archive.</param>
            /// <returns>The matching <see cref="ZipArchiveEntry" />, or <see langword="null" /> if not found.</returns>
            public ZipArchiveEntry FindArchiveEntry(string normalizedEntryPath)
            {
                if (archive == null || string.IsNullOrWhiteSpace(normalizedEntryPath))
                {
                    return null;
                }

                return archive.Entries.FirstOrDefault(item => !item.FullName.IsArchiveDirectoryEntry() && string.Equals(item.FullName.NormalizeArchiveEntryPath(), normalizedEntryPath, StringComparison.Ordinal));
            }
        }
    }
}
