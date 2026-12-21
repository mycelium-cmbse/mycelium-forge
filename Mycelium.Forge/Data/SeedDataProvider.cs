// ------------------------------------------------------------------------------------------------
// <copyright file="SeedDataProvider.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Data
{
    using System.Text.Json;
    using System.Text.Json.Serialization;

    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Serializer.Json;

    /// <summary>
    /// Lazily loads and caches reference and development <see cref="SeedData" /> entities and seed artifact paths from
    /// configured disk resources.
    /// </summary>
    public class SeedDataProvider : ISeedDataProvider
    {
        /// <summary>
        /// The JSON serializer options used to parse account role mappings.
        /// </summary>
        private static readonly JsonSerializerOptions RolesSerializerOptions = new()
        {
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// The lazily loaded and cached development <see cref="SeedData" /> instance.
        /// </summary>
        private readonly Lazy<SeedData> devSeedData;

        /// <summary>
        /// The seed configuration options.
        /// </summary>
        private readonly SeedOptions options;

        /// <summary>
        /// The lazily loaded and cached reference <see cref="SeedData" /> instance.
        /// </summary>
        private readonly Lazy<SeedData> referenceData;

        /// <summary>
        /// Initializes a new instance of the <see cref="SeedDataProvider" /> class.
        /// </summary>
        /// <param name="options">The injected <see cref="IOptions{SeedOptions}" /> configuration.</param>
        public SeedDataProvider(IOptions<SeedOptions> options)
        {
            this.options = options.Value;
            this.referenceData = new Lazy<SeedData>(this.LoadReferenceData);
            this.devSeedData = new Lazy<SeedData>(this.LoadDevSeedData);
        }

        /// <summary>
        /// Gets the loaded reference <see cref="SeedData" /> entities (countries, package types, and licenses), loading
        /// and caching them on first access.
        /// </summary>
        /// <returns>The reference <see cref="SeedData" /> instance.</returns>
        public SeedData GetReferenceData()
        {
            return this.referenceData.Value;
        }

        /// <summary>
        /// Gets the loaded development <see cref="SeedData" /> entities combined with reference data, loading and caching
        /// them on first access.
        /// </summary>
        /// <returns>The development <see cref="SeedData" /> instance.</returns>
        public SeedData GetDevSeedData()
        {
            return this.devSeedData.Value;
        }

        /// <summary>
        /// Gets the resolved path on disk to the seed artifact archive file.
        /// </summary>
        /// <returns>The resolved seed artifact file path.</returns>
        public string GetArtifactFilePath()
        {
            return ResolveFilePath(this.options.ArtifactFilePath);
        }

        /// <summary>
        /// Verifies that the development <see cref="Forge" /> defines at least one administrator and that all configured
        /// administrator identifiers refer to seeded <see cref="Account" /> entities.
        /// </summary>
        /// <param name="forge">The development <see cref="Forge" /> entity.</param>
        /// <param name="accounts">The seeded accounts.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when the <see cref="Forge" /> defines no administrators or references an undefined administrator account.
        /// </exception>
        private static void ValidateForgeAdministrators(Forge forge, List<Account> accounts)
        {
            if (forge.Administrator.Count == 0)
            {
                throw new InvalidOperationException("Development seed Forge must define at least one administrator.");
            }

            var accountIds = accounts.Select(account => account.Id).ToHashSet();
            var missingAdministratorIds = forge.Administrator.Where(administratorId => !accountIds.Contains(administratorId)).ToList();

            if (missingAdministratorIds.Count > 0)
            {
                throw new InvalidOperationException($"Development seed Forge administrators refer to undefined accounts: {string.Join(", ", missingAdministratorIds)}.");
            }
        }

        /// <summary>
        /// Verifies that every role mapping refers to a seeded account and that every seeded account has a non-null role mapping.
        /// </summary>
        /// <param name="accounts">The seeded accounts.</param>
        /// <param name="accountRoles">The account-to-role mappings.</param>
        /// <exception cref="InvalidOperationException">
        /// Thrown when a mapping refers to an unknown account, an account has no mapping, or an account has a null role list.
        /// </exception>
        private static void ValidateAccountRoles(List<Account> accounts, Dictionary<Guid, IReadOnlyList<RoleKind>> accountRoles)
        {
            var missingAccountIds = accountRoles.Keys.Except(accounts.Select(account => account.Id)).ToList();

            if (missingAccountIds.Count > 0)
            {
                throw new InvalidOperationException($"Seed roles refer to undefined accounts: {string.Join(", ", missingAccountIds)}.");
            }

            var unmappedAccount = accounts.Find(account => !accountRoles.ContainsKey(account.Id));

            if (unmappedAccount != null)
            {
                throw new InvalidOperationException($"Account '{unmappedAccount.ShortName}' ({unmappedAccount.Id}) has no entry in the seed roles.");
            }

            var nullRolesAccount = accounts.Find(account => accountRoles[account.Id] == null);

            if (nullRolesAccount != null)
            {
                throw new InvalidOperationException($"Account '{nullRolesAccount.ShortName}' ({nullRolesAccount.Id}) has a null role list in the seed roles.");
            }
        }

        /// <summary>
        /// Resolves a configured path against the current working directory when present, otherwise relative to
        /// <see cref="AppContext.BaseDirectory" />, when not already rooted.
        /// </summary>
        /// <remarks>
        /// Default seed resource paths are supplied exclusively by <see cref="SeedOptions" />; explicitly configuring
        /// an empty or whitespace path fails fast rather than silently falling back to defaults.
        /// </remarks>
        /// <param name="configuredPath">The configured file path.</param>
        /// <returns>The resolved absolute file path.</returns>
        /// <exception cref="ArgumentException">
        /// Thrown when <paramref name="configuredPath" /> is <see langword="null" />, empty, or consists only of white-space characters.
        /// </exception>
        private static string ResolveFilePath(string configuredPath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(configuredPath);

            if (Path.IsPathRooted(configuredPath))
            {
                return configuredPath;
            }

            var currentDirectoryPath = Path.GetFullPath(configuredPath);
            return File.Exists(currentDirectoryPath) ? currentDirectoryPath : Path.Combine(AppContext.BaseDirectory, configuredPath);
        }

        /// <summary>
        /// Loads account-to-role mappings from the specified JSON file.
        /// </summary>
        /// <param name="rolesFilePath">The resolved path to the roles JSON file.</param>
        /// <returns>A dictionary mapping account identifiers to their assigned realm roles.</returns>
        private static Dictionary<Guid, IReadOnlyList<RoleKind>> LoadRoles(string rolesFilePath)
        {
            if (!File.Exists(rolesFilePath))
            {
                throw new FileNotFoundException($"Seed roles JSON file was not found at '{rolesFilePath}'.", rolesFilePath);
            }

            using var stream = File.OpenRead(rolesFilePath);
            var roles = JsonSerializer.Deserialize<Dictionary<Guid, IReadOnlyList<RoleKind>>>(stream, RolesSerializerOptions);
            return roles ?? new Dictionary<Guid, IReadOnlyList<RoleKind>>();
        }

        /// <summary>
        /// Loads and constructs the reference <see cref="SeedData" /> instance from disk.
        /// </summary>
        /// <returns>The populated reference <see cref="SeedData" /> instance.</returns>
        private SeedData LoadReferenceData()
        {
            var referenceFilePath = ResolveFilePath(this.options.ReferenceFilePath);

            if (!File.Exists(referenceFilePath))
            {
                throw new FileNotFoundException($"Reference seed data JSON file was not found at '{referenceFilePath}'.", referenceFilePath);
            }

            using var stream = File.OpenRead(referenceFilePath);
            List<IThing> things = [.. new DeSerializer().DeSerialize(stream)];

            return new SeedData
            {
                Countries = [.. things.OfType<Country>()],
                PackageTypes = [.. things.OfType<PackageType>()],
                Licenses = [.. things.OfType<License>()]
            };
        }

        /// <summary>
        /// Loads, validates, and constructs the development <see cref="SeedData" /> instance combined with reference data.
        /// </summary>
        /// <returns>The populated development <see cref="SeedData" /> instance.</returns>
        private SeedData LoadDevSeedData()
        {
            var referenceSeedData = this.GetReferenceData();
            var devFilePath = ResolveFilePath(this.options.DevFilePath);

            if (!File.Exists(devFilePath))
            {
                throw new FileNotFoundException($"Development seed data JSON file was not found at '{devFilePath}'.", devFilePath);
            }

            using var stream = File.OpenRead(devFilePath);
            List<IThing> things = [.. new DeSerializer().DeSerialize(stream)];

            var forges = things.OfType<Forge>().ToList();

            if (forges.Count != 1)
            {
                throw new InvalidOperationException($"Expected exactly one Forge entity in '{devFilePath}', but found {forges.Count}.");
            }

            var devForge = forges[0];
            List<Country> clonedCountries = [];

            foreach (var country in referenceSeedData.Countries)
            {
                var cloned = country.Clone();
                cloned.Owner = devForge.Id;
                clonedCountries.Add(cloned);
            }

            List<PackageType> clonedPackageTypes = [];

            foreach (var packageType in referenceSeedData.PackageTypes)
            {
                var cloned = packageType.Clone();
                cloned.Owner = devForge.Id;
                clonedPackageTypes.Add(cloned);
            }

            var accounts = things.OfType<Account>().ToList();
            ValidateForgeAdministrators(devForge, accounts);
            var accountRoles = LoadRoles(ResolveFilePath(this.options.RolesFilePath));
            ValidateAccountRoles(accounts, accountRoles);

            return new SeedData
            {
                Forge = devForge,
                Countries = clonedCountries,
                PackageTypes = clonedPackageTypes,
                Licenses = referenceSeedData.Licenses,
                Accounts = accounts,
                AccountRoles = accountRoles,
                Organizations = [.. things.OfType<Organization>()],
                Addresses = [.. things.OfType<Address>()],
                OrganizationInvitations = [.. things.OfType<OrganizationInvitation>()],
                Packages = [.. things.OfType<Package>()],
                PackageVersions = [.. things.OfType<PackageVersion>()],
                PackageInvitations = [.. things.OfType<PackageInvitation>()],
                ApiKeys = [.. things.OfType<APIKey>()]
            };
        }
    }
}
