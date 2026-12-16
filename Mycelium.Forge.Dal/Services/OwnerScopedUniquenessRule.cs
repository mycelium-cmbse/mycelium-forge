// ------------------------------------------------------------------------------------------------
// <copyright file="OwnerScopedUniquenessRule.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Dal.Services
{
    using Mycelium.Forge.Common;

    /// <summary>
    /// Describes an owner-scoped uniqueness constraint for a property of <typeparamref name="T" /> within its owning parent.
    /// </summary>
    /// <typeparam name="T">The domain entity type implementing <see cref="IThing" />.</typeparam>
    /// <typeparam name="TValue">The type of the property value that must be unique within the owner.</typeparam>
    /// <param name="OwnerPropertyName">The name of the owner reference property on <typeparamref name="T" />.</param>
    /// <param name="OwnerSelector">A selector returning the owning parent identifier for a <typeparamref name="T" /> instance.</param>
    /// <param name="PropertyName">The name of the value property that must be unique within the owner.</param>
    /// <param name="ValueSelector">A selector returning the value of <paramref name="PropertyName" /> for a <typeparamref name="T" /> instance.</param>
    public sealed record OwnerScopedUniquenessRule<T, TValue>(string OwnerPropertyName, Func<T, Guid?> OwnerSelector, string PropertyName, Func<T, TValue> ValueSelector) where T : class, IThing;
}
