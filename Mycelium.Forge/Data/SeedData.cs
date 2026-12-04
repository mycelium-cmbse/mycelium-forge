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
    using Mycelium.Forge.Serializer.Json;

    /// <summary>
    /// Provides centralized development seed data entities loaded from disk for database persistence.
    /// </summary>
    public static class SeedData
    {
        /// <summary>
        /// The static identifier of the seeded account for Regis André.
        /// </summary>
        private static readonly Guid RegisAccountId = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331601");

        /// <summary>
        /// The static identifier of the seeded account for Stefan Kramer.
        /// </summary>
        private static readonly Guid StefanAccountId = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331602");

        /// <summary>
        /// The static identifier of the seeded account for J. Klein.
        /// </summary>
        private static readonly Guid KleinAccountId = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331603");

        /// <summary>
        /// The static identifier of the seeded account for M. Blanc.
        /// </summary>
        private static readonly Guid BlancAccountId = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331604");

        /// <summary>
        /// The static identifier of the seeded account for A. Novak.
        /// </summary>
        private static readonly Guid NovakAccountId = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331605");

        /// <summary>
        /// Initializes static members of the <see cref="SeedData" /> class by deserializing entities from
        /// <see cref="DefaultSeedFilePath" />.
        /// </summary>
        static SeedData()
        {
            var things = Load(DefaultSeedFilePath);

            Forge = things.OfType<Forge>().Single();
            Countries = [.. things.OfType<Country>()];
            PackageTypes = [.. things.OfType<PackageType>()];
            Licenses = [.. things.OfType<License>()];
            Accounts = [.. things.OfType<Account>()];
            Organizations = [.. things.OfType<Organization>()];
            OrganizationInvitations = [.. things.OfType<OrganizationInvitation>()];
            Packages = [.. things.OfType<Package>()];
            PackageVersions = [.. things.OfType<PackageVersion>()];
            PackageInvitations = [.. things.OfType<PackageInvitation>()];
            ApiKeys = [.. things.OfType<APIKey>()];

            RegisAccount = Accounts.First(account => account.Id == RegisAccountId);
            StefanAccount = Accounts.First(account => account.Id == StefanAccountId);
            KleinAccount = Accounts.First(account => account.Id == KleinAccountId);
            BlancAccount = Accounts.First(account => account.Id == BlancAccountId);
            NovakAccount = Accounts.First(account => account.Id == NovakAccountId);

            AccountRoles = new Dictionary<Guid, IReadOnlyList<RoleKind>>
            {
                { RegisAccountId, [RoleKind.InstallationAdministrator, RoleKind.Account] },
                { StefanAccountId, [RoleKind.Account] },
                { KleinAccountId, [RoleKind.PlatformOperator, RoleKind.Account] },
                { BlancAccountId, [RoleKind.Account] },
                { NovakAccountId, [RoleKind.Account] }
            };
        }

        /// <summary>
        /// Gets the default path on disk to the seed data JSON file.
        /// </summary>
        public static string DefaultSeedFilePath { get; } = Path.Combine(AppContext.BaseDirectory, "Data", "Resources", "seed.json");

        /// <summary>
        /// Gets the root Forge platform entity.
        /// </summary>
        public static Forge Forge { get; }

        /// <summary>
        /// Gets the list of initial countries.
        /// </summary>
        public static IReadOnlyList<Country> Countries { get; }

        /// <summary>
        /// Gets the list of initial package types.
        /// </summary>
        public static IReadOnlyList<PackageType> PackageTypes { get; }

        /// <summary>
        /// Gets the list of supported SPDX and proprietary licenses.
        /// </summary>
        /// <remarks>
        /// Source: https://github.com/spdx/license-list-data/tree/main/json/details (curated subset, plus custom Proprietary).
        /// </remarks>
        public static IReadOnlyList<License> Licenses { get; }

        /// <summary>
        /// Gets the primary user account for Regis André.
        /// </summary>
        public static Account RegisAccount { get; }

        /// <summary>
        /// Gets the user account for Stefan Kramer.
        /// </summary>
        public static Account StefanAccount { get; }

        /// <summary>
        /// Gets the user account for J. Klein.
        /// </summary>
        public static Account KleinAccount { get; }

        /// <summary>
        /// Gets the user account for M. Blanc.
        /// </summary>
        public static Account BlancAccount { get; }

        /// <summary>
        /// Gets the user account for A. Novak.
        /// </summary>
        public static Account NovakAccount { get; }

        /// <summary>
        /// Gets the list of initial accounts.
        /// </summary>
        public static IReadOnlyList<Account> Accounts { get; }

        /// <summary>
        /// Gets the identity provider realm roles granted to each seeded account, keyed by account identifier.
        /// </summary>
        public static IReadOnlyDictionary<Guid, IReadOnlyList<RoleKind>> AccountRoles { get; }

        /// <summary>
        /// Gets the list of initial organizations.
        /// </summary>
        public static IReadOnlyList<Organization> Organizations { get; }

        /// <summary>
        /// Gets the master list of seeded package entities.
        /// </summary>
        public static IReadOnlyList<Package> Packages { get; }

        /// <summary>
        /// Gets the master list of seeded package version entities.
        /// </summary>
        public static IReadOnlyList<PackageVersion> PackageVersions { get; }

        /// <summary>
        /// Gets the master list of seeded package invitations.
        /// </summary>
        public static IReadOnlyList<PackageInvitation> PackageInvitations { get; }

        /// <summary>
        /// Gets the master list of seeded organization invitations.
        /// </summary>
        public static IReadOnlyList<OrganizationInvitation> OrganizationInvitations { get; }

        /// <summary>
        /// Gets the master list of API keys.
        /// </summary>
        public static IReadOnlyList<APIKey> ApiKeys { get; }

        /// <summary>
        /// Loads and deserializes seed entities from the specified JSON file path.
        /// </summary>
        /// <param name="filePath">The path to the seed JSON file.</param>
        /// <returns>The deserialized collection of <see cref="IThing" /> entities.</returns>
        public static IReadOnlyList<IThing> Load(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"Seed data JSON file was not found at '{filePath}'.", filePath);
            }

            using var stream = File.OpenRead(filePath);
            return [.. new DeSerializer().DeSerialize(stream)];
        }
    }
}
