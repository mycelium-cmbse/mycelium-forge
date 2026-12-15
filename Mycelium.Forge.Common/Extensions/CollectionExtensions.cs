// ------------------------------------------------------------------------------------------------
// <copyright file="CollectionExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Common.Extensions
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Provides extension methods for collections.
    /// </summary>
    public static class CollectionExtensions
    {
        /// <summary>
        /// Provides extension methods for <see cref="ICollection{T}" />.
        /// </summary>
        /// <param name="collection">The collection to operate on.</param>
        /// <typeparam name="T">The type of elements in the collection.</typeparam>
        extension<T>(ICollection<T> collection)
        {
            /// <summary>
            /// Adds the specified item to the collection if it is not already present.
            /// </summary>
            /// <param name="item">The item to add.</param>
            /// <returns><c>true</c> if the item was added; otherwise, <c>false</c>.</returns>
            public bool AddIfNotExisting(T item)
            {
                if (collection.Contains(item))
                {
                    return false;
                }

                collection.Add(item);
                return true;
            }
        }

        /// <summary>
        /// Provides extension methods for <see cref="IList{T}" /> where <typeparamref name="T" /> is an <see cref="IThing" />.
        /// </summary>
        /// <param name="collection">The list to operate on.</param>
        /// <typeparam name="T">The type of elements implementing <see cref="IThing" />.</typeparam>
        extension<T>(IList<T> collection) where T : class, IThing
        {
            /// <summary>
            /// Adds the specified item or replaces it if an item with the same identifier already exists in the collection.
            /// </summary>
            /// <param name="item">The item to add or replace.</param>
            /// <returns><c>true</c> if the item was added; <c>false</c> if an existing item was replaced.</returns>
            public bool AddOrReplace(T item)
            {
                for (var i = 0; i < collection.Count; i++)
                {
                    if (collection[i].Id != item.Id)
                    {
                        continue;
                    }

                    collection[i] = item;
                    return false;
                }

                collection.Add(item);
                return true;
            }

            /// <summary>
            /// Removes the first item matching the specified identifier from the collection, if present.
            /// </summary>
            /// <param name="id">The identifier of the item to remove.</param>
            /// <returns><c>true</c> if an item was removed; otherwise, <c>false</c>.</returns>
            public bool RemoveById(Guid id)
            {
                var existing = collection.FirstOrDefault(x => x.Id == id);

                if (existing == null)
                {
                    return false;
                }

                collection.Remove(existing);
                return true;
            }
        }
    }
}
