// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using Mycelium.Forge.Common;

    /// <summary>
    /// Provides extension methods for <see cref="IPackageVersion" /> instances.
    /// </summary>
    public static class PackageVersionExtensions
    {
        /// <param name="packageVersion">The package version DTO.</param>
        extension(IPackageVersion packageVersion)
        {
            /// <summary>
            /// Gets the version string from the package version DTO, or returns an empty string if null or empty.
            /// </summary>
            /// <returns>The resolved version string.</returns>
            public string GetVersion()
            {
                return packageVersion?.Version ?? string.Empty;
            }

            /// <summary>
            /// Builds the archive file name for the package version using the specified package's short name.
            /// </summary>
            /// <param name="package">The owning package DTO.</param>
            /// <returns>
            /// The formatted archive file name (<c>{shortName}-{version}</c> or <c>{shortName}-{version}.{extension}</c>),
            /// or an empty string if the package version or package short name is unavailable.
            /// </returns>
            public string GetArchiveFileName(IPackage package)
            {
                return packageVersion.GetArchiveFileName(package?.ShortName);
            }

            /// <summary>
            /// Builds the archive file name for the package version using the specified package short name.
            /// </summary>
            /// <param name="packageShortName">The owning package short name.</param>
            /// <returns>
            /// The formatted archive file name (<c>{shortName}-{version}</c> or <c>{shortName}-{version}.{extension}</c>),
            /// or an empty string if the package version or package short name is unavailable.
            /// </returns>
            public string GetArchiveFileName(string packageShortName)
            {
                if (packageVersion == null || string.IsNullOrWhiteSpace(packageShortName))
                {
                    return string.Empty;
                }

                var baseName = $"{packageShortName}-{packageVersion.GetVersion()}";
                return string.IsNullOrWhiteSpace(packageVersion.FileExtension) ? baseName : $"{baseName}.{packageVersion.FileExtension}";
            }

            /// <summary>
            /// Builds the display label for downloading the package version archive.
            /// </summary>
            /// <returns>
            /// <c>"Download {extension}"</c> when <see cref="IPackageVersion.FileExtension" /> is present; otherwise,
            /// <c>"Download"</c>.
            /// </returns>
            public string GetDownloadLabel()
            {
                return string.IsNullOrWhiteSpace(packageVersion?.FileExtension) ? "Download" : $"Download {packageVersion.FileExtension}";
            }
        }
    }
}
