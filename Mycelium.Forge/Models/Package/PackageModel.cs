// ------------------------------------------------------------------------------------------------
// <copyright file="PackageModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Models.Package
{
    using Mycelium.Forge.Common;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.ViewModels.Rows;

    /// <summary>
    /// Represents a package item displayed in the catalog sections, package lists, and package settings.
    /// </summary>
    public class PackageModel : IPackageRowItem
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PackageModel" /> class.
        /// </summary>
        public PackageModel()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PackageModel" /> class with specified properties.
        /// </summary>
        /// <param name="package">The underlying package DTO.</param>
        /// <param name="publisher">The publisher namespace or author handle.</param>
        /// <param name="version">The package release version.</param>
        /// <param name="format">The format name (e.g., SysML v2, ECSS-E-TM-10-25 Annex C, Capella).</param>
        /// <param name="tags">The tags string.</param>
        /// <param name="downloadCount">The number of downloads.</param>
        /// <param name="dependentsCount">The number of dependents.</param>
        public PackageModel(IPackage package, string publisher = "", string version = "", string format = PackageFormatConstants.SysMlV2, string tags = "", int downloadCount = 0, int dependentsCount = 0)
        {
            this.Package = package;
            this.Publisher = publisher;
            this.Version = version;
            this.Format = format;
            this.Tags = tags;
            this.DownloadCount = downloadCount;
            this.DependentsCount = dependentsCount;
        }

        /// <summary>
        /// Gets or sets the underlying package DTO.
        /// </summary>
        public IPackage Package { get; set; }

        /// <summary>
        /// Gets the package name.
        /// </summary>
        public string Name => this.Package?.Name ?? string.Empty;

        /// <summary>
        /// Gets the package short name.
        /// </summary>
        public string ShortName => this.Package?.ShortName ?? string.Empty;

        /// <summary>
        /// Gets the full scoped package identifier.
        /// </summary>
        public string FullName => !string.IsNullOrEmpty(this.Publisher) && !string.IsNullOrEmpty(this.Name)
            ? $"{this.Publisher}/{this.Name}"
            : this.Name ?? string.Empty;

        /// <summary>
        /// Gets the package description.
        /// </summary>
        public string Description => this.Package?.Description ?? string.Empty;

        /// <summary>
        /// Gets or sets the format name.
        /// </summary>
        public string Format { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the publisher namespace or author.
        /// </summary>
        public string Publisher { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the package release version.
        /// </summary>
        public string Version { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the tags string.
        /// </summary>
        public string Tags { get; set; } = string.Empty;

        /// <summary>
        /// Gets or sets the number of downloads.
        /// </summary>
        public int DownloadCount { get; set; }

        /// <summary>
        /// Gets or sets the number of dependents.
        /// </summary>
        public int DependentsCount { get; set; }

        /// <summary>
        /// Gets the visibility of the package from the underlying package DTO.
        /// </summary>
        public VisibilityKind Visibility => this.Package?.Visibility ?? VisibilityKind.PUBLIC;

        /// <summary>
        /// Gets the relative elapsed time since the last publish.
        /// </summary>
        public string LastPublished => this.Package != null && this.Package.CreatedAt != default
            ? this.Package.CreatedAt.ToTimeAgo()
            : string.Empty;

        /// <summary>
        /// Gets the UTC creation timestamp of the package.
        /// </summary>
        public DateTime CreatedAt => this.Package?.CreatedAt ?? default;

        /// <summary>
        /// Gets or sets the user's role for this package.
        /// </summary>
        public PackageInvitationKind Role { get; set; } = PackageInvitationKind.OWNER;

        /// <summary>
        /// Gets or sets the SPDX license identifier of the package.
        /// </summary>
        public string License { get; set; } = "Apache-2.0";
    }
}
