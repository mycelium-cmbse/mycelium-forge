// ------------------------------------------------------------------------------------------------
// <copyright file="IAddressesManagerViewModel.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.ViewModels.Common.Addresses
{
    using DynamicData;

    using ErrorOr;

    using Mycelium.Forge.Common;

    /// <summary>
    /// Defines the view model contract for managing the addresses of an <see cref="IScope" />.
    /// </summary>
    public interface IAddressesManagerViewModel : IDisposable
    {
        /// <summary>
        /// Gets the collection of addresses owned by the scope.
        /// </summary>
        SourceList<Address> Addresses { get; }

        /// <summary>
        /// Gets the countries that can be selected for an address.
        /// </summary>
        IReadOnlyList<ICountry> Countries { get; }

        /// <summary>
        /// Gets or sets the identifier of the primary address of the scope.
        /// </summary>
        Guid? PrimaryAddressId { get; set; }

        /// <summary>
        /// Initializes the view model state asynchronously for the specified <see cref="IScope" />.
        /// </summary>
        /// <param name="scope">The scope whose addresses are managed.</param>
        /// <param name="primaryAddressChanging">The callback invoked to persist a new primary address identifier on the scope.</param>
        /// <returns>A <see cref="Task" /> representing the asynchronous operation.</returns>
        Task InitializeViewModel(IScope scope, Func<Guid?, Task<ErrorOr<Success>>> primaryAddressChanging);

        /// <summary>
        /// Creates a new address for the scope asynchronously. The address becomes the primary address when there is none.
        /// </summary>
        /// <param name="address">The address to create.</param>
        /// <returns>A task indicating the success or failure of the operation.</returns>
        Task<ErrorOr<Success>> CreateAddress(Address address);

        /// <summary>
        /// Updates an existing address of the scope asynchronously.
        /// </summary>
        /// <param name="address">The updated address.</param>
        /// <returns>A task indicating the success or failure of the operation.</returns>
        Task<ErrorOr<Success>> UpdateAddress(Address address);

        /// <summary>
        /// Sets the specified address as the primary address of the scope asynchronously.
        /// </summary>
        /// <param name="addressId">The identifier of the address to mark as primary.</param>
        /// <returns>A task indicating the success or failure of the operation.</returns>
        Task<ErrorOr<Success>> SetPrimaryAddress(Guid addressId);

        /// <summary>
        /// Deletes an address of the scope asynchronously, clearing the primary address first when needed.
        /// </summary>
        /// <param name="addressId">The identifier of the address to delete.</param>
        /// <returns>A task indicating the success or failure of the operation.</returns>
        Task<ErrorOr<Success>> DeleteAddress(Guid addressId);
    }
}
