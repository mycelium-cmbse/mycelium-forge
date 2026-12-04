// ------------------------------------------------------------------------------------------------
// <copyright file="ErrorExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Api
{
    using ErrorOr;

    /// <summary>
    /// Provides extension methods for mapping domain <see cref="Error" /> values to HTTP results.
    /// </summary>
    public static class ErrorExtensions
    {
        /// <param name="error">The domain error to map.</param>
        extension(Error error)
        {
            /// <summary>
            /// Maps a domain <see cref="Error" /> to an appropriate HTTP <see cref="IResult" />.
            /// </summary>
            /// <returns>The corresponding HTTP <see cref="IResult" />.</returns>
            public IResult ToHttpResult()
            {
                return error.Type switch
                {
                    ErrorType.Unauthorized => Results.Unauthorized(),
                    ErrorType.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
                    ErrorType.NotFound => Results.NotFound(),
                    ErrorType.Conflict => Results.Conflict(error.Description),
                    ErrorType.Validation => Results.BadRequest(error.Description),
                    _ => Results.StatusCode(StatusCodes.Status500InternalServerError)
                };
            }
        }
    }
}
