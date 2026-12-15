// ------------------------------------------------------------------------------------------------
// <copyright file="ErrorExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Extensions
{
    using System.Collections.Generic;
    using System.Linq;

    using ErrorOr;

    /// <summary>
    /// Provides extension methods for <see cref="Error" /> collections.
    /// </summary>
    public static class ErrorExtensions
    {
        /// <param name="errors">The collection of errors.</param>
        extension(IEnumerable<Error> errors)
        {
            /// <summary>
            /// Joins the error descriptions into a single comma-separated string.
            /// </summary>
            /// <returns>A comma-separated string containing each error description.</returns>
            public string ToJoinedDescriptions()
            {
                return errors == null ? string.Empty : string.Join(", ", errors.Select(e => e.Description));
            }
        }

        /// <param name="result">The primary <see cref="IErrorOr" /> result.</param>
        extension(IErrorOr result)
        {
            /// <summary>
            /// Collects all <see cref="Error" /> entries from this result and any additional <see cref="IErrorOr" /> results.
            /// </summary>
            /// <param name="others">Additional <see cref="IErrorOr" /> results whose errors should be included.</param>
            /// <returns>A read-only list containing all errors from the provided results, or an empty list if none failed.</returns>
            public IReadOnlyList<Error> CollectErrors(params IErrorOr[] others)
            {
                List<Error> errors = [];

                if (result is { IsError: true, Errors: not null })
                {
                    errors.AddRange(result.Errors);
                }

                if (others == null)
                {
                    return errors;
                }

                foreach (var other in others)
                {
                    if (other is { IsError: true, Errors: not null })
                    {
                        errors.AddRange(other.Errors);
                    }
                }

                return errors;
            }
        }
    }
}
