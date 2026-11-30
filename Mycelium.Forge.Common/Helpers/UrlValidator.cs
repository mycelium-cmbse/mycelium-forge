// ------------------------------------------------------------------------------------------------
// <copyright file="UrlValidator.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Helpers
{
    using System;

    /// <summary>
    /// Provides validation helpers for HTTP and HTTPS URLs.
    /// </summary>
    public static class UrlValidator
    {
        /// <summary>
        /// Determines whether the specified value is a valid absolute HTTP or HTTPS URL.
        /// </summary>
        /// <param name="url">The URL string to validate.</param>
        /// <returns><c>true</c> if the value is a valid absolute HTTP or HTTPS URL; otherwise, <c>false</c>.</returns>
        public static bool IsValidHttpUrl(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }
    }
}
