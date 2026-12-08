// ------------------------------------------------------------------------------------------------
// <copyright file="IOptionsSection.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common
{
    /// <summary>
    /// Defines a contract for configuration options classes that expose their application settings section name.
    /// </summary>
    public interface IOptionsSection
    {
        /// <summary>
        /// Gets the name of the configuration section holding the options.
        /// </summary>
        static abstract string SectionName { get; }
    }
}
