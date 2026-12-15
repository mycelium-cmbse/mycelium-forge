// ------------------------------------------------------------------------------------------------
// <copyright file="SeedData.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Data
{
    using Mycelium.Forge.Common;

    /// <summary>
    /// Represents baseline and development seed data entities and pure factory helpers for database seeding.
    /// </summary>
    public class SeedData
    {
        /// <summary>
        /// Gets the root Forge platform entity.
        /// </summary>
        public Forge Forge { get; init; }

        /// <summary>
        /// Gets the list of initial countries.
        /// </summary>
        public IReadOnlyList<Country> Countries { get; init; } = [];

        /// <summary>
        /// Gets the list of initial tags.
        /// </summary>
        public IReadOnlyList<Tag> Tags { get; init; } = [];

        /// <summary>
        /// Gets the list of initial package types.
        /// </summary>
        public IReadOnlyList<PackageType> PackageTypes { get; init; } = [];

        /// <summary>
        /// Gets the list of supported SPDX and proprietary licenses.
        /// </summary>
        /// <remarks>
        /// Source: https://github.com/spdx/license-list-data/tree/main/json/details (curated subset, plus custom Proprietary).
        /// </remarks>
        public IReadOnlyList<License> Licenses { get; init; } = [];

        /// <summary>
        /// Gets the list of initial accounts.
        /// </summary>
        public IReadOnlyList<Account> Accounts { get; init; } = [];

        /// <summary>
        /// Gets the identity provider realm roles granted to each seeded account, keyed by account identifier.
        /// </summary>
        public IReadOnlyDictionary<Guid, IReadOnlyList<RoleKind>> AccountRoles { get; init; } = new Dictionary<Guid, IReadOnlyList<RoleKind>>();

        /// <summary>
        /// Gets the list of initial organizations.
        /// </summary>
        public IReadOnlyList<Organization> Organizations { get; init; } = [];

        /// <summary>
        /// Gets the master list of seeded organization invitations.
        /// </summary>
        public IReadOnlyList<OrganizationInvitation> OrganizationInvitations { get; init; } = [];

        /// <summary>
        /// Gets the master list of seeded package entities.
        /// </summary>
        public IReadOnlyList<Package> Packages { get; init; } = [];

        /// <summary>
        /// Gets the master list of seeded package version entities.
        /// </summary>
        public IReadOnlyList<PackageVersion> PackageVersions { get; init; } = [];

        /// <summary>
        /// Gets the master list of seeded package invitations.
        /// </summary>
        public IReadOnlyList<PackageInvitation> PackageInvitations { get; init; } = [];

        /// <summary>
        /// Gets the master list of API keys.
        /// </summary>
        public IReadOnlyList<APIKey> ApiKeys { get; init; } = [];

        /// <summary>
        /// Generates a system <see cref="UserContext" /> with installation administrator permissions for database and Keycloak
        /// seeding operations.
        /// </summary>
        /// <returns>A configured <see cref="UserContext" /> instance.</returns>
        public static UserContext GenerateSystemUserContext()
        {
            return new UserContext
            {
                AccountId = Guid.Empty,
                Username = "system",
                CurrentRoles = [RoleKind.InstallationAdministrator, RoleKind.Account]
            };
        }

        /// <summary>
        /// Generates the baseline bootstrap administrator <see cref="Account" /> owned by the specified Forge instance.
        /// </summary>
        /// <param name="forgeId">The unique identifier of the owning <see cref="Common.Forge" />.</param>
        /// <param name="options">The bootstrap administrator configuration options.</param>
        /// <returns>A configured baseline <see cref="Account" /> entity.</returns>
        public static Account GenerateBaselineAccount(Guid forgeId, BootstrapAdminOptions options)
        {
            return new Account
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = options.Name,
                ShortName = options.ShortName,
                Email = options.Email,
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };
        }

        /// <summary>
        /// Generates the baseline root <see cref="Common.Forge" /> entity associated with the specified bootstrap administrator.
        /// </summary>
        /// <param name="forgeId">The unique identifier to assign to the <see cref="Common.Forge" />.</param>
        /// <param name="adminAccountId">The unique identifier of the initial administrator <see cref="Account" />.</param>
        /// <returns>A configured baseline <see cref="Common.Forge" /> entity.</returns>
        public static Forge GenerateBaselineForge(Guid forgeId, Guid adminAccountId)
        {
            return new Forge
            {
                Id = forgeId,
                Name = "Mycelium Forge",
                ShortName = "forge",
                Description = "The central package registry and distribution platform for MBSE model libraries.",
                Administrator = [adminAccountId],
                Account = [adminAccountId]
            };
        }

        /// <summary>
        /// Generates the baseline ISO 3166-1 <see cref="Country" /> reference entities owned by the specified Forge instance.
        /// </summary>
        /// <param name="forgeId">The unique identifier of the owning <see cref="Common.Forge" />.</param>
        /// <returns>A read-only list of configured <see cref="Country" /> entities.</returns>
        public IReadOnlyList<Country> GenerateCountries(Guid forgeId)
        {
            return
            [
                .. this.Countries.Select(country => new Country
                {
                    Id = Guid.NewGuid(),
                    Owner = forgeId,
                    Alpha2Code = country.Alpha2Code,
                    Alpha3Code = country.Alpha3Code,
                    NumericCode = country.NumericCode,
                    Name = country.Name
                })
            ];
        }

        /// <summary>
        /// Generates the baseline <see cref="PackageType" /> reference entities owned by the specified Forge instance.
        /// </summary>
        /// <param name="forgeId">The unique identifier of the owning <see cref="Common.Forge" />.</param>
        /// <returns>A read-only list of configured <see cref="PackageType" /> entities.</returns>
        public IReadOnlyList<PackageType> GeneratePackageTypes(Guid forgeId)
        {
            return
            [
                .. this.PackageTypes.Select(packageType => new PackageType
                {
                    Id = Guid.NewGuid(),
                    Owner = forgeId,
                    Name = packageType.Name,
                    Description = packageType.Description
                })
            ];
        }
    }
}
