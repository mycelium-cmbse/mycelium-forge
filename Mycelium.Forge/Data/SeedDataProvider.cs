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
            var devFilePath = this.ResolveDevFilePath();
            return Path.Combine(Path.GetDirectoryName(devFilePath) ?? AppContext.BaseDirectory, "seed_model.kpar");
        }

        /// <summary>
        /// Resolves a configured path against the current working directory when present, otherwise relative to
        /// <see cref="AppContext.BaseDirectory" />, when not already rooted.
        /// </summary>
        /// <param name="path">The configured file path.</param>
        /// <returns>The resolved absolute file path.</returns>
        private static string ResolvePath(string path)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(path);

            if (Path.IsPathRooted(path))
            {
                return path;
            }

            var currentDirectoryPath = Path.GetFullPath(path);
            return File.Exists(currentDirectoryPath) ? currentDirectoryPath : Path.Combine(AppContext.BaseDirectory, path);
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
        /// Resolves the configured reference seed data JSON file path, falling back to the default path when unset.
        /// </summary>
        /// <returns>The resolved reference seed data JSON file path.</returns>
        private string ResolveReferenceFilePath()
        {
            var configuredPath = string.IsNullOrWhiteSpace(this.options.ReferenceFilePath)
                ? Path.Combine("Data", "Resources", "seed-reference.json")
                : this.options.ReferenceFilePath;

            return ResolvePath(configuredPath);
        }

        /// <summary>
        /// Resolves the configured development seed data JSON file path, falling back to the default path when unset.
        /// </summary>
        /// <returns>The resolved development seed data JSON file path.</returns>
        private string ResolveDevFilePath()
        {
            var configuredPath = string.IsNullOrWhiteSpace(this.options.DevFilePath)
                ? Path.Combine("Data", "Resources", "seed-dev.json")
                : this.options.DevFilePath;

            return ResolvePath(configuredPath);
        }

        /// <summary>
        /// Loads and constructs the reference <see cref="SeedData" /> instance from disk.
        /// </summary>
        /// <returns>The populated reference <see cref="SeedData" /> instance.</returns>
        private SeedData LoadReferenceData()
        {
            var referenceFilePath = this.ResolveReferenceFilePath();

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
            var devFilePath = this.ResolveDevFilePath();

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

            var rolesFilePath = Path.Combine(Path.GetDirectoryName(devFilePath) ?? AppContext.BaseDirectory, "seed-roles.json");
            var accountRoles = LoadRoles(rolesFilePath);

            return new SeedData
            {
                Forge = devForge,
                Countries = clonedCountries,
                PackageTypes = clonedPackageTypes,
                Licenses = referenceSeedData.Licenses,
                Accounts = [.. things.OfType<Account>()],
                AccountRoles = accountRoles,
                Organizations = [.. things.OfType<Organization>()],
                OrganizationInvitations = [.. things.OfType<OrganizationInvitation>()],
                Packages = [.. things.OfType<Package>()],
                PackageVersions = [.. things.OfType<PackageVersion>()],
                PackageInvitations = [.. things.OfType<PackageInvitation>()],
                ApiKeys = [.. things.OfType<APIKey>()]
            };
        }
    }
}
