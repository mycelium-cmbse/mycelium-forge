// ------------------------------------------------------------------------------------------------
// <copyright file="ApiRoutes.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Defines API route path constants used for endpoints and HTTP client requests.
    /// </summary>
    public static class ApiRoutes
    {
        /// <summary>
        /// The route path for staging package archive uploads.
        /// </summary>
        public const string UploadFileForStage = "/api/v1/upload/stage";

        /// <summary>
        /// The route template for determining whether a scope with the specified short name exists.
        /// </summary>
        public const string ScopeShortNameExists = "/api/v1/internal/scopes/shortnames/{shortName}/exists";

        /// <summary>
        /// The route template for synchronizing an account email update from the identity provider.
        /// </summary>
        public const string InternalAccountEmail = "/api/v1/internal/accounts/{accountId:guid}/email";

        /// <summary>
        /// The base route group path for package-oriented API endpoints.
        /// </summary>
        public const string Packages = "/api/v1/packages";

        /// <summary>
        /// The relative route template for downloading a package version artifact archive within the <see cref="Packages" /> route group.
        /// </summary>
        public const string PackageVersionArtifact = "/{scope}/{name}/{version}/artifact";

        /// <summary>
        /// The relative route template for retrieving a raw file entry from a package version archive within the <see cref="Packages" /> route group.
        /// </summary>
        public const string PackageVersionRawFile = "/{scope}/{name}/{version}/raw";

        /// <summary>
        /// Builds the artifact download route URL for the specified package version.
        /// </summary>
        /// <param name="scope">The owning scope short name.</param>
        /// <param name="name">The package short name.</param>
        /// <param name="version">The package version string.</param>
        /// <returns>The formatted package version artifact download route URL.</returns>
        public static string GetPackageVersionArtifactRoute(string scope, string name, string version)
        {
            return $"{Packages}/{Uri.EscapeDataString(scope)}/{Uri.EscapeDataString(name)}/{Uri.EscapeDataString(version)}/artifact";
        }

        /// <summary>
        /// Builds the raw file route URL for the specified package version and archive entry path.
        /// </summary>
        /// <param name="scope">The owning scope short name.</param>
        /// <param name="name">The package short name.</param>
        /// <param name="version">The package version string.</param>
        /// <param name="entryPath">The relative path of the file inside the archive.</param>
        /// <returns>The formatted raw file route URL.</returns>
        public static string GetPackageVersionRawFileRoute(string scope, string name, string version, string entryPath)
        {
            return $"{Packages}/{Uri.EscapeDataString(scope)}/{Uri.EscapeDataString(name)}/{Uri.EscapeDataString(version)}/raw?path={Uri.EscapeDataString(entryPath)}";
        }
    }
}
