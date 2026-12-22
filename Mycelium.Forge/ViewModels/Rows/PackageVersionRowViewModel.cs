// ------------------------------------------------------------------------------------------------
// <copyright file="PackageVersionRowViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.Rows
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;

    /// <summary>
    /// Represents the display data for a single published package version row in the versions table.
    /// </summary>
    public sealed class PackageVersionRowViewModel
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PackageVersionRowViewModel" /> class.
        /// </summary>
        private PackageVersionRowViewModel()
        {
        }

        /// <summary>
        /// Gets the unique identifier of the package version.
        /// </summary>
        public Guid Id { get; private init; }

        /// <summary>
        /// Gets the display version string.
        /// </summary>
        public string Version { get; private init; } = string.Empty;

        /// <summary>
        /// Gets the UTC publication date of the package version.
        /// </summary>
        public DateTime PublicationDate { get; private init; }

        /// <summary>
        /// Gets the archive size in bytes.
        /// </summary>
        public long SizeInBytes { get; private init; }

        /// <summary>
        /// Gets a value indicating whether the version is listed.
        /// </summary>
        public bool Listed { get; private init; }

        /// <summary>
        /// Gets the release notes text for the version.
        /// </summary>
        public string ReleaseNotes { get; private init; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether this is the latest release.
        /// </summary>
        public bool IsLatest { get; private init; }

        /// <summary>
        /// Gets a value indicating whether this version passed all validation checks.
        /// </summary>
        /// <remarks>
        /// Currently always <see langword="true" /> as placeholder data until validation checks are integrated from model
        /// version 0.7.0 (#266).
        /// </remarks>
        public bool IsValidated { get; private init; }

        /// <summary>
        /// Gets the number of dependent packages or projects using this version.
        /// </summary>
        public int DependentCount { get; private init; }

        /// <summary>
        /// Gets the direct download route URL for the version artifact.
        /// </summary>
        public string DownloadUrl { get; private init; } = string.Empty;

        /// <summary>
        /// Gets a value indicating whether the version defines release notes content.
        /// </summary>
        public bool HasReleaseNotes => !string.IsNullOrWhiteSpace(this.ReleaseNotes);

        /// <summary>
        /// Generates <see cref="PackageVersionRowViewModel" /> instances for the specified package versions and related things,
        /// ordered descending by semantic version.
        /// </summary>
        /// <param name="versions">The collection of <see cref="IPackageVersion" /> instances.</param>
        /// <param name="things">The collection of related <see cref="IThing" /> instances containing packages and scopes.</param>
        /// <returns>An enumerable of <see cref="PackageVersionRowViewModel" /> instances.</returns>
        public static IEnumerable<PackageVersionRowViewModel> GenerateRows(IEnumerable<IPackageVersion> versions, IEnumerable<IThing> things)
        {
            var thingsList = things?.ToList() ?? [];
            var packages = thingsList.OfType<IPackage>().ToList();
            var scopes = thingsList.OfType<IScope>().ToList();

            var orderedVersions = versions.OrderByDescending(v => v.Version, SemanticVersionComparer.Instance).ToList();
            var latestVersion = orderedVersions.FirstOrDefault();

            foreach (var version in orderedVersions)
            {
                var package = packages.FirstOrDefault(p => p.Id == version.Owner);
                var owner = package != null ? scopes.FirstOrDefault(s => s.Id == package.Owner) : null;
                var formattedVersion = version.GetVersion();

                var downloadUrl = owner != null
                    ? ApiRoutes.GetPackageVersionArtifactRoute(owner.ShortName, package.ShortName, formattedVersion)
                    : string.Empty;

                yield return new PackageVersionRowViewModel
                {
                    Id = version.Id,
                    Version = formattedVersion,
                    PublicationDate = version.PublicationDate,
                    SizeInBytes = version.SizeInBytes,
                    Listed = version.Listed,
                    ReleaseNotes = version.ReleaseNotes,
                    IsLatest = version == latestVersion,

                    // Placeholder until validation checks are integrated from model version 0.7.0 (#266).
                    IsValidated = true,
                    DependentCount = 0,
                    DownloadUrl = downloadUrl
                };
            }
        }
    }
}
