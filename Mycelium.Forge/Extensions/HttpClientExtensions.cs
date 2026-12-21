// ------------------------------------------------------------------------------------------------
// <copyright file="HttpClientExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    /// <summary>
    /// Extension methods for configuring <see cref="HttpClient" /> instances.
    /// </summary>
    public static class HttpClientExtensions
    {
        /// <param name="httpClient">The <see cref="HttpClient" /> instance to configure.</param>
        extension(HttpClient httpClient)
        {
            /// <summary>
            /// Sets <see cref="HttpClient.BaseAddress" /> with a trailing slash when <paramref name="baseUrl" /> is
            /// non-whitespace so relative request URIs preserve any base path prefix (such as <c>/auth/</c>).
            /// </summary>
            /// <param name="baseUrl">The base URL to assign.</param>
            public void ConfigureBaseAddress(string baseUrl)
            {
                ArgumentNullException.ThrowIfNull(httpClient);

                if (!string.IsNullOrWhiteSpace(baseUrl))
                {
                    httpClient.BaseAddress = new Uri($"{baseUrl.Trim().TrimEnd('/')}/");
                }
            }
        }
    }
}
