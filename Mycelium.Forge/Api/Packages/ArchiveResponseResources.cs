// ------------------------------------------------------------------------------------------------
// <copyright file="ArchiveResponseResources.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Api.Packages
{
    using System.IO.Compression;

    using Mycelium.Forge.Services;

    /// <summary>
    /// Composite disposable registered on the HTTP response to dispose the <see cref="ZipArchive" /> and clean up the
    /// temporary spooled archive file once streaming completes.
    /// </summary>
    public sealed class ArchiveResponseResources : IDisposable
    {
        /// <summary>
        /// The opened <see cref="ZipArchive" /> instance.
        /// </summary>
        private readonly ZipArchive archive;

        /// <summary>
        /// The <see cref="IPackageArchiveService" /> used to delete the temporary archive file.
        /// </summary>
        private readonly IPackageArchiveService packageArchiveService;

        /// <summary>
        /// The path to the temporary spooled archive file.
        /// </summary>
        private readonly string tempFilePath;

        /// <summary>
        /// Initializes a new instance of the <see cref="ArchiveResponseResources" /> class.
        /// </summary>
        /// <param name="archive">The opened <see cref="ZipArchive" />.</param>
        /// <param name="tempFilePath">The path to the temporary spooled archive file.</param>
        /// <param name="packageArchiveService">The <see cref="IPackageArchiveService" /> used for cleanup.</param>
        public ArchiveResponseResources(ZipArchive archive, string tempFilePath, IPackageArchiveService packageArchiveService)
        {
            this.archive = archive;
            this.tempFilePath = tempFilePath;
            this.packageArchiveService = packageArchiveService;
        }

        /// <summary>
        /// Disposes the underlying <see cref="ZipArchive" /> and deletes the temporary spooled archive file.
        /// </summary>
        public void Dispose()
        {
            try
            {
                this.archive.Dispose();
            }
            finally
            {
                this.packageArchiveService.CleanupTempFile(this.tempFilePath);
            }
        }
    }
}
