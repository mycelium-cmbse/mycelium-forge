// ------------------------------------------------------------------------------------------------
// <copyright file="OwnerScopedUniquenessRule.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Generator.Models
{
    using uml4net.Classification;

    /// <summary>
    /// Represents a parent-scoped uniqueness rule derived from an OCL <c>self.&lt;collection&gt;-&gt;isUnique(...)</c>
    /// invariant on a composite owner class.
    /// </summary>
    /// <param name="OwnerProperty">The reverse composite owner reference <see cref="IProperty" /> on the child class.</param>
    /// <param name="UniqueProperty">The scalar data-type <see cref="IProperty" /> on the child class that must be unique within the owner.</param>
    public sealed record OwnerScopedUniquenessRule(IProperty OwnerProperty, IProperty UniqueProperty);
}
