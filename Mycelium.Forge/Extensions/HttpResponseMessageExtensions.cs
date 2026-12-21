// ------------------------------------------------------------------------------------------------
// <copyright file="HttpResponseMessageExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Extensions
{
    using System.Net;

    using ErrorOr;

    /// <summary>
    /// Extension methods for translating <see cref="HttpResponseMessage" /> status codes into <see cref="ErrorOr{TValue}" />
    /// results.
    /// </summary>
    public static class HttpResponseMessageExtensions
    {
        /// <param name="response">The <see cref="HttpResponseMessage" /> to inspect.</param>
        extension(HttpResponseMessage response)
        {
            /// <summary>
            /// Converts the HTTP status code of <paramref name="response" /> into an <see cref="ErrorOr{Success}" /> result,
            /// mapping non-success status codes to the corresponding <see cref="Error" /> type.
            /// </summary>
            /// <param name="errorCode">The error code assigned when the response indicates failure.</param>
            /// <param name="description">The error description assigned when the response indicates failure.</param>
            /// <returns>
            /// <see cref="Result.Success" /> if the status code indicates success; otherwise a mapped <see cref="Error" />.
            /// </returns>
            public ErrorOr<Success> ToErrorOr(string errorCode, string description)
            {
                ArgumentNullException.ThrowIfNull(response);

                if (response.IsSuccessStatusCode)
                {
                    return Result.Success;
                }

                return response.StatusCode switch
                {
                    HttpStatusCode.BadRequest or HttpStatusCode.UnprocessableEntity => Error.Validation(errorCode, description),
                    HttpStatusCode.Unauthorized => Error.Unauthorized(errorCode, description),
                    HttpStatusCode.Forbidden => Error.Forbidden(errorCode, description),
                    HttpStatusCode.NotFound => Error.NotFound(errorCode, description),
                    HttpStatusCode.Conflict => Error.Conflict(errorCode, description),
                    _ => Error.Failure(errorCode, description)
                };
            }
        }
    }
}
