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
    using System.Diagnostics.CodeAnalysis;
    using System.Text.Json;

    using Mycelium.Forge.Common;

    using Nager.Country;

    /// <summary>
    /// Provides centralized development seed data entities for database persistence.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static class SeedData
    {
        /// <summary>
        /// The JSON serializer options used when parsing the embedded SPDX license seed resource.
        /// </summary>
        private static readonly JsonSerializerOptions LicenseJsonOptions = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };

        static SeedData()
        {
            var forgeId = Guid.NewGuid();

            RegisAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331601"),
                Owner = forgeId,
                Name = "R. André",
                ShortName = "r-andre",
                Email = "regis.andre@starion.eu",
                Website = "https://stariongroup.eu",
                Origin = "Toulouse, France",
                Status = ScopeStatusKind.ACTIVE
            };

            StefanAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331602"),
                Owner = forgeId,
                Name = "S. Kramer",
                ShortName = "s-kramer",
                Email = "stefan.kramer@starion.eu",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            KleinAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331603"),
                Owner = forgeId,
                Name = "J. Klein",
                ShortName = "j-klein",
                Email = "j.klein@esa.int",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            BlancAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331604"),
                Owner = forgeId,
                Name = "M. Blanc",
                ShortName = "m-blanc",
                Email = "m.blanc@starion.eu",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            NovakAccount = new Account
            {
                Id = Guid.Parse("c7e6d9d6-f1c4-4b95-b66f-8e182c331605"),
                Owner = forgeId,
                Name = "A. Novak",
                ShortName = "a-novak",
                Email = "a.novak@esa.int",
                Origin = "local",
                Status = ScopeStatusKind.ACTIVE
            };

            Accounts =
            [
                RegisAccount,
                StefanAccount,
                KleinAccount,
                BlancAccount,
                NovakAccount
            ];

            AccountRoles = new Dictionary<Guid, IReadOnlyList<RoleKind>>
            {
                { RegisAccount.Id, [RoleKind.InstallationAdministrator, RoleKind.Account] },
                { StefanAccount.Id, [RoleKind.Account] },
                { KleinAccount.Id, [RoleKind.PlatformOperator, RoleKind.Account] },
                { BlancAccount.Id, [RoleKind.Account] },
                { NovakAccount.Id, [RoleKind.Account] }
            };

            Forge = new Forge
            {
                Id = forgeId,
                Name = "Mycelium Forge",
                ShortName = "forge",
                Description = "The central package registry and distribution platform for MBSE model libraries.",
                Administrator = [RegisAccount.Id],
                Account =
                [
                    RegisAccount.Id,
                    StefanAccount.Id,
                    KleinAccount.Id,
                    BlancAccount.Id,
                    NovakAccount.Id
                ]
            };

            Countries =
            [
                .. new CountryProvider().GetCountries().Select(country => new Country
                {
                    Id = Guid.NewGuid(),
                    Owner = forgeId,
                    Alpha2Code = country.Alpha2Code.ToString(),
                    Alpha3Code = country.Alpha3Code.ToString(),
                    NumericCode = country.NumericCode.ToString("D3"),
                    Name = country.CommonName
                }).Where(country => !string.IsNullOrWhiteSpace(country.Alpha2Code) && !string.IsNullOrWhiteSpace(country.Alpha3Code) && !string.IsNullOrWhiteSpace(country.NumericCode) && !string.IsNullOrWhiteSpace(country.Name))
            ];

            SysmlV2PackageType = new PackageType
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = PackageFormatConstants.SysMlV2,
                Description = "Systems Modeling Language v2 package format."
            };

            Cdp4CometPackageType = new PackageType
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = PackageFormatConstants.Cdp4Comet,
                Description = "Concurrent Design Platform COMET data definitions."
            };

            CapellaPackageType = new PackageType
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = PackageFormatConstants.Capella,
                Description = "Capella system architecture and Arcadia methodology models."
            };

            PackageTypes =
            [
                SysmlV2PackageType,
                Cdp4CometPackageType,
                CapellaPackageType
            ];

            Licenses = LoadLicenses();

            var apache2LicenseId = FindLicenseId("Apache-2.0");
            var mitLicenseId = FindLicenseId("MIT");
            var bsd3LicenseId = FindLicenseId("BSD-3-Clause");
            var lgpl3LicenseId = FindLicenseId("LGPL-3.0-only");
            var epl2LicenseId = FindLicenseId("EPL-2.0");
            var eupl12LicenseId = FindLicenseId("EUPL-1.2");

            StarionOrganization = new Organization
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = "Starion Group",
                ShortName = "starion",
                Email = "contact@stariongroup.eu",
                Origin = "Systems engineering models and ECSS mission libraries for early-phase spacecraft design.",
                Status = ScopeStatusKind.ACTIVE,
                Administrator = [RegisAccount.Id, StefanAccount.Id],
                Member = [RegisAccount.Id, StefanAccount.Id, KleinAccount.Id, BlancAccount.Id]
            };

            EsaOrganization = new Organization
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = "European Space Agency",
                ShortName = "esa",
                Email = "contact@esa.int",
                Origin = "European Space Agency engineering libraries and flight dynamics models.",
                Status = ScopeStatusKind.ACTIVE,
                Administrator = [KleinAccount.Id],
                Member = [KleinAccount.Id, NovakAccount.Id]
            };

            OmgOrganization = new Organization
            {
                Id = Guid.NewGuid(),
                Owner = forgeId,
                Name = "Object Management Group",
                ShortName = "omg",
                Email = "info@omg.org",
                Origin = "Official SysML v2 and KerML specification standard libraries.",
                Status = ScopeStatusKind.ACTIVE,
                Administrator = [RegisAccount.Id],
                Member = [RegisAccount.Id]
            };

            Organizations =
            [
                StarionOrganization,
                EsaOrganization,
                OmgOrganization
            ];

            SysmlIsqQuantitiesPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = OmgOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "SysMLv2-ISQ-Quantities",
                ShortName = "sysmlv2-isq-quantities",
                Description = "Standard quantities and units definition package for SysML v2 models based on ISO/IEC 80000.",
                HomepageUrl = "https://www.omg.org/spec/SysML/2.0",
                DocumentationUrl = "https://www.omg.org/spec/SysML/2.0/About-SysML",
                RepositoryUrl = "https://github.com/Systems-Modeling/SysML-v2-Release",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            SysmlKernelLibraryPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = OmgOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "SysMLv2-Kernel-Library",
                ShortName = "sysmlv2-kernel-library",
                Description = "Fundamental KerML metamodel library containing base types, collections, and control functions.",
                DocumentationUrl = "https://www.omg.org/spec/KerML/1.0",
                RepositoryUrl = "https://github.com/Systems-Modeling/SysML-v2-Release",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            EcssEnvironmentPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = EsaOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "ECSS-E-ST-10-04C",
                ShortName = "ecss-e-st-10-04c",
                Description = "Space environment definitions and planetary constants for mission analysis and spacecraft design.",
                HomepageUrl = "https://ecss.nl/standard/ecss-e-st-10-04c-rev-1-space-environment-15-june-2020/",
                DocumentationUrl = "https://ecss.nl/standards/ecss-e-standards/",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [NovakAccount.Id],
                PackageMaintainer = [RegisAccount.Id]
            };

            EcssPowerSubsystemPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = StarionOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "ECSS-MM-PWR",
                ShortName = "ecss-mm-pwr",
                Description = "ECSS mission model: Power subsystem. Part definitions for power bus, battery, solar array, and PCU.",
                HomepageUrl = "https://stariongroup.eu/solutions/mbse",
                DocumentationUrl = "https://docs.mycelium-forge.eu/packages/ecss-mm-pwr",
                RepositoryUrl = "https://github.com/STARIONGROUP/ecss-mm-pwr",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            SmallSatPlatformPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = StarionOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "SmallSat-Platform-Model",
                ShortName = "smallsat-platform-model",
                Description = "Parametric smallsat platform model including propulsion and telemetry budget templates.",
                RepositoryUrl = "https://github.com/STARIONGROUP/smallsat-platform-model",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            EcssRfCommsPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = StarionOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "ecss-e-st-32-10c",
                ShortName = "ecss-e-st-32-10c",
                Description = "RF telecommunication link budget and space communication interfaces.",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            Cdp4CometCorePackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = StarionOrganization.Id,
                PackageType = Cdp4CometPackageType.Id,
                Name = "CDP4-COMET-Core",
                ShortName = "cdp4-comet-core",
                Description = "Core concurrent engineering data definitions and iteration exchange schemas for ECSS-E-TM-10-25.",
                HomepageUrl = "https://www.cdp4.org",
                DocumentationUrl = "https://docs.cdp4.org",
                RepositoryUrl = "https://github.com/STARIONGROUP/COMET-SDK-Community-Edition",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [StefanAccount.Id],
                PackageMaintainer = [RegisAccount.Id]
            };

            CapellaSystemTemplatePackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = EsaOrganization.Id,
                PackageType = CapellaPackageType.Id,
                Name = "Capella-System-Template",
                ShortName = "capella-system-template",
                Description = "Arcadia methodology operational analysis and system architecture template for space instruments.",
                HomepageUrl = "https://mbse-capella.org",
                RepositoryUrl = "https://github.com/eclipse-capella/capella",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [KleinAccount.Id],
                PackageMaintainer = [StefanAccount.Id, RegisAccount.Id]
            };

            EcssMechanicalPackage = new Package
            {
                Id = Guid.NewGuid(),
                Owner = StarionOrganization.Id,
                PackageType = SysmlV2PackageType.Id,
                Name = "ecss-e-st-31-01c",
                ShortName = "ecss-e-st-31-01c",
                Description = "Structural and mechanical engineering domain metamodels and loads analysis.",
                DocumentationUrl = "https://ecss.nl/standard/ecss-e-st-31-01c-thermal-control-general-requirements/",
                Visibility = VisibilityKind.PUBLIC,
                Listed = true,
                PackageOwner = [RegisAccount.Id],
                PackageMaintainer = [StefanAccount.Id]
            };

            var baseDate = DateTime.UtcNow;

            const string seedChecksum = "65846a5822634106bc07d4fc81798f0d2895e5277a7ec706921253741d02cb2f";
            const int seedSizeInBytes = 3636;

            PackageVersions =
            [
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    PublicationDate = baseDate.AddDays(-30),
                    Owner = SysmlIsqQuantitiesPackage.Id,
                    Version = "2025.2.0",
                    DownloadCount = 1400,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    Readme = """
                             # SysMLv2-ISQ-Quantities

                             Standard International System of Quantities (ISQ) units, dimensions, and quantity kinds for **SysML v2** models.

                             ## Usage

                             ```sysml
                             import ISQ::*;
                             import SI::*;

                             part spacecraft {
                                 attribute mass :> ISQ::mass = 450 [kg];
                             }
                             ```

                             ## Included Libraries

                             - Base SI and derived units
                             - Mechanics, thermodynamics, and electromagnetism quantities
                             - Dimensionless ratios and conversion factors
                             """,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = SysmlKernelLibraryPackage.Id,
                    PublicationDate = baseDate.AddDays(-30),
                    Version = "2025.2.0",
                    DownloadCount = 2100,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssEnvironmentPackage.Id,
                    Version = "1.0.0",
                    PublicationDate = baseDate.AddDays(-60),
                    DownloadCount = 860,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [eupl12LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssPowerSubsystemPackage.Id,
                    Version = "1.2.0",
                    DownloadCount = 210,
                    PublicationDate = baseDate.AddDays(-14),
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    Readme = """
                             # ECSS-MM-PWR

                             ECSS mission model for spacecraft electrical power subsystems.

                             ## Contents

                             | Block | Purpose |
                             | --- | --- |
                             | `SolarArray` | Photovoltaic generation and degradation profile |
                             | `BatteryPack` | Depth-of-discharge and thermal limits |
                             | `PowerControlUnit` | Bus regulation and load switching |

                             ## Notes

                             > Aligns with ECSS-E-ST-20C power bus requirements.
                             """,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = SmallSatPlatformPackage.Id,
                    Version = "0.8.2",
                    Listed = true,
                    DownloadCount = 145,
                    PublicationDate = baseDate.AddDays(-21),
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [apache2LicenseId, mitLicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssRfCommsPackage.Id,
                    PublicationDate = baseDate.AddDays(-60),
                    Version = "0.3.0",
                    DownloadCount = 190,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [bsd3LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = Cdp4CometCorePackage.Id,
                    Version = "10.25.1",
                    PublicationDate = baseDate.AddDays(-30),
                    DownloadCount = 320,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "zip",
                    SizeInBytes = seedSizeInBytes,
                    Readme = """
                             # CDP4-COMET-Core

                             Reference data model and exchange definitions compliant with **ECSS-E-TM-10-25**.

                             - Parameter and parameter override definitions
                             - Iteration and option baseline snapshots
                             - Domain of expertise ownership rules
                             """,
                    ApplicableLicenses = [lgpl3LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = CapellaSystemTemplatePackage.Id,
                    Version = "6.1.0",
                    DownloadCount = 185,
                    PublicationDate = baseDate.AddDays(-90),
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "zip",
                    SizeInBytes = seedSizeInBytes,
                    Readme = """
                             # Capella-System-Template

                             Arcadia starter template covering Operational Analysis, System Analysis, and Logical Architecture layers.
                             """,
                    ApplicableLicenses = [epl2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    PublicationDate = baseDate.AddDays(-90),
                    Owner = EcssMechanicalPackage.Id,
                    Version = "1.0.0",
                    DownloadCount = 165,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = SysmlIsqQuantitiesPackage.Id,
                    Version = "2025.1.0",
                    PublicationDate = baseDate.AddDays(-120),
                    DownloadCount = 980,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = SysmlKernelLibraryPackage.Id,
                    PublicationDate = baseDate.AddDays(-120),
                    Version = "2025.1.0",
                    DownloadCount = 1450,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssEnvironmentPackage.Id,
                    Version = "0.9.0",
                    Listed = true,
                    DownloadCount = 320,
                    PublicationDate = baseDate.AddDays(-150),
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [eupl12LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssPowerSubsystemPackage.Id,
                    Version = "1.1.0",
                    PublicationDate = baseDate.AddDays(-104),
                    DownloadCount = 180,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    Readme = """
                             # ECSS-MM-PWR (1.1.0)

                             Initial ECSS electrical power subsystem metamodel release.
                             """,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = EcssPowerSubsystemPackage.Id,
                    Version = "1.0.0",
                    DownloadCount = 95,
                    PublicationDate = baseDate.AddDays(-194),
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "kpar",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [apache2LicenseId]
                },
                new PackageVersion
                {
                    Id = Guid.NewGuid(),
                    Owner = Cdp4CometCorePackage.Id,
                    Version = "10.25.0",
                    PublicationDate = baseDate.AddDays(-120),
                    DownloadCount = 185,
                    Listed = true,
                    CheckSum = seedChecksum,
                    FileExtension = "zip",
                    SizeInBytes = seedSizeInBytes,
                    ApplicableLicenses = [lgpl3LicenseId]
                }
            ];

            Packages =
            [
                SysmlIsqQuantitiesPackage,
                SysmlKernelLibraryPackage,
                EcssEnvironmentPackage,
                EcssPowerSubsystemPackage,
                SmallSatPlatformPackage,
                EcssRfCommsPackage,
                Cdp4CometCorePackage,
                CapellaSystemTemplatePackage,
                EcssMechanicalPackage
            ];

            foreach (var package in Packages)
            {
                package.Version = PackageVersions.Where(x => x.Owner == package.Id).Select(x => x.Id).ToList();
            }

            PackageInvitations =
            [
                CreatePackageInvitation(RegisAccount, SysmlIsqQuantitiesPackage, BlancAccount, PackageInvitationKind.MAINTAINER),
                CreatePackageInvitation(StefanAccount, Cdp4CometCorePackage, NovakAccount, PackageInvitationKind.MAINTAINER),
                CreatePackageInvitation(KleinAccount, CapellaSystemTemplatePackage, BlancAccount, PackageInvitationKind.MAINTAINER),
                CreatePackageInvitation(NovakAccount, EcssEnvironmentPackage, KleinAccount, PackageInvitationKind.MAINTAINER),
                CreatePackageInvitation(BlancAccount, EcssPowerSubsystemPackage, KleinAccount, PackageInvitationKind.MAINTAINER)
            ];

            OrganizationInvitations =
            [
                new OrganizationInvitation
                {
                    Id = Guid.NewGuid(),
                    Owner = RegisAccount.Id,
                    Organization = StarionOrganization.Id,
                    Target = NovakAccount.Id,
                    OrganizationInvitationKind = OrganizationInvitationKind.MEMBER,
                    Status = InvitationStatusKind.PENDING,
                    ExperiesAt = DateTime.UtcNow.AddDays(7)
                },
                new OrganizationInvitation
                {
                    Id = Guid.NewGuid(),
                    Owner = RegisAccount.Id,
                    Organization = StarionOrganization.Id,
                    Target = BlancAccount.Id,
                    OrganizationInvitationKind = OrganizationInvitationKind.ADMINISTRATOR,
                    Status = InvitationStatusKind.PENDING,
                    ExperiesAt = DateTime.UtcNow.AddDays(7)
                }
            ];

            ApiKeys =
            [
                new APIKey
                {
                    Id = Guid.NewGuid(),
                    Owner = RegisAccount.Id,
                    Name = "ci-publish",
                    ExpiresAt = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc),
                    LastUsedAt = DateTime.UtcNow.AddDays(-3),
                    RevokedAt = null,
                    SecretHash = [1, 2, 3],
                    Permissions = ["read", "write"]
                },
                new APIKey
                {
                    Id = Guid.NewGuid(),
                    Owner = RegisAccount.Id,
                    Name = "release-bot",
                    ExpiresAt = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc),
                    LastUsedAt = DateTime.UtcNow.AddDays(-14),
                    RevokedAt = null,
                    SecretHash = [1, 2, 3],
                    Permissions = ["read", "write"]
                },
                new APIKey
                {
                    Id = Guid.NewGuid(),
                    Owner = RegisAccount.Id,
                    Name = "local-dev",
                    ExpiresAt = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc),
                    LastUsedAt = DateTime.UtcNow.AddDays(-30),
                    RevokedAt = null,
                    SecretHash = [1, 2, 3],
                    Permissions = ["read", "write"]
                }
            ];
        }

        /// <summary>
        /// Gets the root Forge platform entity.
        /// </summary>
        public static Forge Forge { get; }

        /// <summary>
        /// Gets the list of initial countries.
        /// </summary>
        public static IReadOnlyList<Country> Countries { get; }

        /// <summary>
        /// Gets the SysML v2 package type entity.
        /// </summary>
        public static PackageType SysmlV2PackageType { get; }

        /// <summary>
        /// Gets the CDP4-COMET package type entity.
        /// </summary>
        public static PackageType Cdp4CometPackageType { get; }

        /// <summary>
        /// Gets the Capella package type entity.
        /// </summary>
        public static PackageType CapellaPackageType { get; }

        /// <summary>
        /// Gets the list of initial package types.
        /// </summary>
        public static IReadOnlyList<PackageType> PackageTypes { get; }

        /// <summary>
        /// Gets the list of supported SPDX and proprietary licenses.
        /// </summary>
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
        /// Gets the Starion Group organization.
        /// </summary>
        public static Organization StarionOrganization { get; }

        /// <summary>
        /// Gets the European Space Agency organization.
        /// </summary>
        public static Organization EsaOrganization { get; }

        /// <summary>
        /// Gets the Object Management Group organization.
        /// </summary>
        public static Organization OmgOrganization { get; }

        /// <summary>
        /// Gets the list of initial organizations.
        /// </summary>
        public static IReadOnlyList<Organization> Organizations { get; }

        /// <summary>
        /// Gets the package entity for SysMLv2-ISQ-Quantities.
        /// </summary>
        public static Package SysmlIsqQuantitiesPackage { get; }

        /// <summary>
        /// Gets the package entity for SysMLv2-Kernel-Library.
        /// </summary>
        public static Package SysmlKernelLibraryPackage { get; }

        /// <summary>
        /// Gets the package entity for ECSS-E-ST-10-04C.
        /// </summary>
        public static Package EcssEnvironmentPackage { get; }

        /// <summary>
        /// Gets the package entity for ECSS-MM-PWR.
        /// </summary>
        public static Package EcssPowerSubsystemPackage { get; }

        /// <summary>
        /// Gets the package entity for SmallSat-Platform-Model.
        /// </summary>
        public static Package SmallSatPlatformPackage { get; }

        /// <summary>
        /// Gets the package entity for ecss-e-st-32-10c.
        /// </summary>
        public static Package EcssRfCommsPackage { get; }

        /// <summary>
        /// Gets the package entity for CDP4-COMET-Core.
        /// </summary>
        public static Package Cdp4CometCorePackage { get; }

        /// <summary>
        /// Gets the package entity for Capella-System-Template.
        /// </summary>
        public static Package CapellaSystemTemplatePackage { get; }

        /// <summary>
        /// Gets the package entity for ecss-e-st-31-01c.
        /// </summary>
        public static Package EcssMechanicalPackage { get; }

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
        /// Creates a <see cref="PackageInvitation" /> instance linked to the specified owning <see cref="Account" />, target
        /// <see cref="Package" />, and recipient <see cref="Account" />.
        /// </summary>
        /// <param name="owner">The owning account.</param>
        /// <param name="package">The target package.</param>
        /// <param name="target">The invited target account.</param>
        /// <param name="kind">The invited package role.</param>
        /// <returns>A configured <see cref="PackageInvitation" /> entity.</returns>
        private static PackageInvitation CreatePackageInvitation(Account owner, Package package, Account target, PackageInvitationKind kind)
        {
            var invitation = new PackageInvitation
            {
                Id = Guid.NewGuid(),
                Owner = owner.Id,
                Package = package.Id,
                Target = target.Id,
                PackageInvitationKind = kind,
                Status = InvitationStatusKind.PENDING,
                ExperiesAt = DateTime.UtcNow.AddDays(14)
            };

            owner.OwnedPackageInvitation.Add(invitation.Id);
            return invitation;
        }

        /// <summary>
        /// Loads the curated SPDX license definitions from the embedded <c>licenses.json</c> resource.
        /// </summary>
        /// <returns>A read-only list of <see cref="License" /> entities.</returns>
        private static IReadOnlyList<License> LoadLicenses()
        {
            const string resourceName = "Mycelium.Forge.Data.Resources.licenses.json";
            using var stream = typeof(SeedData).Assembly.GetManifestResourceStream(resourceName) ?? throw new InvalidOperationException($"Embedded license resource '{resourceName}' was not found.");

            var records = JsonSerializer.Deserialize<List<JsonElement>>(stream, LicenseJsonOptions) ?? [];

            return
            [
                .. records.Select(record => new License
                {
                    Id = Guid.NewGuid(),
                    Name = record.GetProperty("name").GetString(),
                    SpdxIdentifier = record.GetProperty("spdxIdentifier").GetString(),
                    LicenseText = record.GetProperty("licenseText").GetString()
                })
            ];
        }

        /// <summary>
        /// Resolves the unique identifier of the seeded license matching the specified SPDX identifier.
        /// </summary>
        /// <param name="spdxIdentifier">The SPDX short-form identifier to resolve.</param>
        /// <returns>The <see cref="Guid" /> of the matching seeded <see cref="License" />.</returns>
        private static Guid FindLicenseId(string spdxIdentifier)
        {
            return Licenses.First(license => license.SpdxIdentifier.Equals(spdxIdentifier, StringComparison.OrdinalIgnoreCase)).Id;
        }
    }
}
