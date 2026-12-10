// ------------------------------------------------------------------------------------------------
// <copyright file="PackageLimitsOptions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Represents configuration limits for package uploads and archive previews, bound from the
    /// <see cref="SectionName" /> section of the application settings.
    /// </summary>
    public class PackageLimitsOptions : IOptionsSection
    {
        /// <summary>
        /// The name of the configuration section holding the package limit settings.
        /// </summary>
        public static string SectionName => "PackageLimits";

        /// <summary>
        /// Gets or sets the maximum allowed package upload file size in megabytes.
        /// </summary>
        public long MaximumUploadFileSizeInMb { get; set; } = 250;

        /// <summary>
        /// Gets or sets the maximum archive size in megabytes allowed for inline preview and raw entry retrieval.
        /// </summary>
        public long MaximumArchivePreviewSizeInMb { get; set; } = 100;
    }
}
