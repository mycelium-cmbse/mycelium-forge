// ------------------------------------------------------------------------------------------------
// <copyright file="ArchivePreviewCacheCleanupHostedService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    /// <summary>
    /// Hosted service that clears any leftover spooled archive preview directory on application startup.
    /// </summary>
    public class ArchivePreviewCacheCleanupHostedService : IHostedService
    {
        /// <summary>
        /// The directory path used for temporary spooled archive preview files.
        /// </summary>
        private readonly string cacheDirectory;

        /// <summary>
        /// The logger for diagnostic output.
        /// </summary>
        private readonly ILogger<ArchivePreviewCacheCleanupHostedService> logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="ArchivePreviewCacheCleanupHostedService" /> class.
        /// </summary>
        /// <param name="logger">The logger for diagnostic output.</param>
        public ArchivePreviewCacheCleanupHostedService(ILogger<ArchivePreviewCacheCleanupHostedService> logger)
        {
            this.logger = logger;
            this.cacheDirectory = Path.Combine(Path.GetTempPath(), PackageArchiveService.CacheDirectoryName);
        }

        /// <summary>
        /// Triggered when the application host is ready to start the service, deleting any leftover archive preview cache directory.
        /// </summary>
        /// <param name="cancellationToken">Indicates that the start process has been aborted.</param>
        /// <returns>A completed <see cref="Task" />.</returns>
        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (!Directory.Exists(this.cacheDirectory))
            {
                return Task.CompletedTask;
            }

            try
            {
                Directory.Delete(this.cacheDirectory, true);
            }
            catch (Exception exception)
            {
                this.logger.LogWarning(exception, "Failed to delete existing archive preview cache directory {Directory}.", this.cacheDirectory);
            }

            return Task.CompletedTask;
        }

        /// <summary>
        /// Triggered when the application host is performing a graceful shutdown.
        /// </summary>
        /// <param name="cancellationToken">Indicates that the shutdown process should no longer be graceful.</param>
        /// <returns>A completed <see cref="Task" />.</returns>
        public Task StopAsync(CancellationToken cancellationToken)
        {
            return Task.CompletedTask;
        }
    }
}
