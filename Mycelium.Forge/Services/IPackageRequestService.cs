// ------------------------------------------------------------------------------------------------
// <copyright file="IPackageRequestService.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Services
{
    /// <summary>
    /// Defines HTTP request handling operations for package archive downloads and raw archive entry streaming.
    /// </summary>
    public interface IPackageRequestService
    {
        /// <summary>
        /// Streams the package archive for the specified scope, package name, and version after enforcing read permissions.
        /// </summary>
        /// <param name="scope">The owning scope short name.</param>
        /// <param name="name">The package short name.</param>
        /// <param name="version">The package version string.</param>
        /// <param name="httpContext">The current <see cref="HttpContext" />.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A streaming file result on success, or an HTTP error or not-modified result.</returns>
        Task<IResult> DownloadPackageVersionAsync(string scope, string name, string version, HttpContext httpContext, CancellationToken token = default);

        /// <summary>
        /// Streams a single raw entry from a package version archive after enforcing read permissions.
        /// </summary>
        /// <param name="scope">The owning scope short name.</param>
        /// <param name="name">The package short name.</param>
        /// <param name="version">The package version string.</param>
        /// <param name="path">The relative path of the entry inside the archive.</param>
        /// <param name="httpContext">The current <see cref="HttpContext" />.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>A streaming file result for the archive entry on success, or an HTTP error or not-modified result.</returns>
        Task<IResult> GetPackageVersionRawFileAsync(string scope, string name, string version, string path, HttpContext httpContext, CancellationToken token = default);
    }
}
