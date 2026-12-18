// ------------------------------------------------------------------------------------------------
// <copyright file="TagFilterOption.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Enums
{
    /// <summary>
    /// Specifies the curation category filter options for administrator tag filtering.
    /// </summary>
    public enum TagFilterOption
    {
        /// <summary>
        /// Include all tags regardless of curation status.
        /// </summary>
        All,

        /// <summary>
        /// Filter to curated tags only.
        /// </summary>
        Curated,

        /// <summary>
        /// Filter to non-curated community tags only.
        /// </summary>
        Community
    }
}
