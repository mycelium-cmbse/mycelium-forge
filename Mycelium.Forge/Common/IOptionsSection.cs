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
    /// <remarks>
    /// Intentionally scoped to the <c>Mycelium.Forge</c> host project (used by
    /// <c>OptionsServiceCollectionExtensions.AddOptionsSection&lt;TOptions&gt;</c>) so lower packable and infrastructure
    /// libraries (<c>Mycelium.Forge.Common</c>, <c>Mycelium.Forge.Storage</c>, <c>Mycelium.Forge.Outbox</c>) remain
    /// decoupled from host configuration-binding plumbing and can expose <c>SectionName</c> as a compile-time
    /// <see langword="const" />.
    /// </remarks>
    public interface IOptionsSection
    {
        /// <summary>
        /// Gets the name of the configuration section holding the options.
        /// </summary>
        static abstract string SectionName { get; }
    }
}
