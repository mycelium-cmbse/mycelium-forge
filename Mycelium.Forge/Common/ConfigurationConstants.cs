// ------------------------------------------------------------------------------------------------
// <copyright file="ConfigurationConstants.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Provides constant keys for application configuration settings.
    /// </summary>
    public static class ConfigurationConstants
    {
        /// <summary>
        /// The configuration key for the maximum upload file size in megabytes.
        /// </summary>
        public const string MaximumUploadFileSizeInMb = "MaximumUploadFileSizeInMB";

        /// <summary>
        /// The configuration key for the maximum archive size in megabytes allowed for inline preview.
        /// </summary>
        public const string MaximumArchivePreviewSizeInMb = "MaximumArchivePreviewSizeInMB";

        /// <summary>
        /// The default maximum archive size in megabytes allowed for inline preview.
        /// </summary>
        public const int DefaultMaximumArchivePreviewSizeInMb = 100;

        /// <summary>
        /// The maximum individual file size in bytes allowed for inline preview rendering.
        /// </summary>
        public const long MaximumFilePreviewSizeInBytes = 5 * 1024 * 1024;
    }
}
