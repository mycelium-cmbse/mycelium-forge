// ------------------------------------------------------------------------------------------------
// <copyright file="SeedDataProviderTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Data
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;

    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Data;
    using Mycelium.Forge.Serializer.Json;

    [TestFixture]
    public class SeedDataProviderTestFixture
    {
        private string tempDirectory;

        [SetUp]
        public void SetUp()
        {
            this.tempDirectory = Path.Combine(Path.GetTempPath(), $"SeedDataProviderTests_{Guid.NewGuid():N}");
            Directory.CreateDirectory(this.tempDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(this.tempDirectory))
            {
                Directory.Delete(this.tempDirectory, true);
            }
        }

        [Test]
        public void VerifyGetReferenceData()
        {
            // Case 1: Valid seed-reference.json loads reference entities lazily without requiring DevFilePath to exist
            var referenceForgeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var countryId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var packageTypeId = Guid.Parse("33333333-3333-3333-3333-333333333333");
            var licenseId = Guid.Parse("44444444-4444-4444-4444-444444444444");

            List<IThing> referenceThings =
            [
                new Country { Id = countryId, Owner = referenceForgeId, Alpha2Code = "NL", Alpha3Code = "NLD", NumericCode = "528", Name = "Netherlands" },
                new PackageType { Id = packageTypeId, Owner = referenceForgeId, Name = PackageFormatConstants.SysMlV2, Description = "SysML v2" },
                new License { Id = licenseId, Name = "MIT License", SpdxIdentifier = "MIT", LicenseText = "MIT text" }
            ];

            var validDirectory = Path.Combine(this.tempDirectory, "reference-valid");
            Directory.CreateDirectory(validDirectory);
            var validReferencePath = Path.Combine(validDirectory, "seed-reference.json");
            WriteSeedFile(validReferencePath, referenceThings);

            var missingDevPath = Path.Combine(this.tempDirectory, "nonexistent-dev.json");
            var provider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = missingDevPath }));
            var firstReferenceData = provider.GetReferenceData();
            var secondReferenceData = provider.GetReferenceData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstReferenceData.Forge, Is.Null);
                Assert.That(firstReferenceData.Accounts, Is.Empty);
                Assert.That(firstReferenceData.Addresses, Is.Empty);
                Assert.That(firstReferenceData.Countries, Has.Count.EqualTo(1));
                Assert.That(firstReferenceData.Countries[0].Alpha2Code, Is.EqualTo("NL"));
                Assert.That(firstReferenceData.Countries[0].Owner, Is.EqualTo(referenceForgeId));
                Assert.That(firstReferenceData.PackageTypes, Has.Count.EqualTo(1));
                Assert.That(firstReferenceData.PackageTypes[0].Name, Is.EqualTo(PackageFormatConstants.SysMlV2));
                Assert.That(firstReferenceData.PackageTypes[0].Owner, Is.EqualTo(referenceForgeId));
                Assert.That(firstReferenceData.Licenses, Has.Count.EqualTo(1));
                Assert.That(firstReferenceData.Licenses[0].SpdxIdentifier, Is.EqualTo("MIT"));
                Assert.That(secondReferenceData, Is.SameAs(firstReferenceData));
            }

            // Case 2: Missing ReferenceFilePath does not throw in constructor and throws FileNotFoundException on GetReferenceData
            var missingReferencePath = Path.Combine(this.tempDirectory, "missing-reference.json");
            SeedDataProvider? missingProvider = null;
            Assert.That(() => missingProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = missingReferencePath })), Throws.Nothing);
            Assert.That(() => missingProvider!.GetReferenceData(), Throws.TypeOf<FileNotFoundException>());

            // Case 3: Invalid JSON in ReferenceFilePath throws JsonException
            var invalidReferencePath = Path.Combine(this.tempDirectory, "invalid-reference.json");
            File.WriteAllText(invalidReferencePath, "{ invalid");
            var invalidProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = invalidReferencePath }));
            Assert.That(() => invalidProvider.GetReferenceData(), Throws.InstanceOf<JsonException>());

            // Case 4: Relative path resolves against current working directory when the file exists there
            var originalCurrentDirectory = Directory.GetCurrentDirectory();

            try
            {
                Directory.SetCurrentDirectory(validDirectory);
                var cwdProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = "seed-reference.json" }));
                var cwdReferenceData = cwdProvider.GetReferenceData();
                Assert.That(cwdReferenceData.Countries, Has.Count.EqualTo(1));
            }
            finally
            {
                Directory.SetCurrentDirectory(originalCurrentDirectory);
            }
        }

        [Test]
        public void VerifyGetDevSeedData()
        {
            // Case 1: Valid seed-reference.json + seed-dev.json + companion seed-roles.json loads entities, resolves roles, rebinds Country/PackageType Owner without mutating GetReferenceData, and caches lazily
            var referenceForgeId = Guid.Parse("10000000-0000-0000-0000-000000000001");
            var devForgeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var adminAccountId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var memberAccountId = Guid.Parse("33333333-3333-3333-3333-333333333333");
            var countryId = Guid.Parse("44444444-4444-4444-4444-444444444444");
            var packageTypeId = Guid.Parse("55555555-5555-5555-5555-555555555555");
            var licenseId = Guid.Parse("66666666-6666-6666-6666-666666666666");
            var addressId = Guid.Parse("77777777-7777-7777-7777-777777777777");

            List<IThing> referenceThings =
            [
                new Country { Id = countryId, Owner = referenceForgeId, Alpha2Code = "AD", Alpha3Code = "AND", NumericCode = "020", Name = "Andorra" },
                new PackageType { Id = packageTypeId, Owner = referenceForgeId, Name = PackageFormatConstants.SysMlV2, Description = "SysML v2" },
                new License { Id = licenseId, Name = "MIT License", SpdxIdentifier = "MIT", LicenseText = "MIT text" }
            ];

            List<IThing> devThings =
            [
                new Forge { Id = devForgeId, Name = "Custom Forge", ShortName = "custom-forge", Administrator = [adminAccountId], Account = [adminAccountId, memberAccountId] },
                new Account { Id = adminAccountId, Owner = devForgeId, Name = "Alice Admin", ShortName = "alice-admin", Email = "alice@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE, Address = [addressId], PrimaryAddress = addressId },
                new Account { Id = memberAccountId, Owner = devForgeId, Name = "Bob Member", ShortName = "bob-member", Email = "bob@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE },
                new Address { Id = addressId, Owner = adminAccountId, Locality = "Toulouse", Country = countryId }
            ];

            var validDirectory = Path.Combine(this.tempDirectory, "valid");
            Directory.CreateDirectory(validDirectory);
            var validReferencePath = Path.Combine(validDirectory, "seed-reference.json");
            var validDevPath = Path.Combine(validDirectory, "seed-dev.json");
            WriteSeedFile(validReferencePath, referenceThings);
            WriteSeedFile(validDevPath, devThings);

            var companionRolesPath = Path.Combine(validDirectory, "seed-roles.json");
            var rolesJson = JsonSerializer.Serialize(new Dictionary<Guid, string[]> { { adminAccountId, [nameof(RoleKind.InstallationAdministrator), nameof(RoleKind.Account)] }, { memberAccountId, [nameof(RoleKind.Account)] } });
            File.WriteAllText(companionRolesPath, rolesJson);

            var provider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = validDevPath, RolesFilePath = companionRolesPath }));
            var referenceData = provider.GetReferenceData();
            var firstDevSeedData = provider.GetDevSeedData();
            var secondDevSeedData = provider.GetDevSeedData();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(firstDevSeedData.Forge.Id, Is.EqualTo(devForgeId));
                Assert.That(firstDevSeedData.Forge.Name, Is.EqualTo("Custom Forge"));
                Assert.That(firstDevSeedData.Accounts, Has.Count.EqualTo(2));
                Assert.That(firstDevSeedData.Accounts[0].ShortName, Is.EqualTo("alice-admin"));
                Assert.That(firstDevSeedData.Accounts[1].ShortName, Is.EqualTo("bob-member"));
                Assert.That(firstDevSeedData.Addresses, Has.Count.EqualTo(1));
                Assert.That(firstDevSeedData.Addresses[0].Id, Is.EqualTo(addressId));
                Assert.That(firstDevSeedData.Addresses[0].Owner, Is.EqualTo(adminAccountId));
                Assert.That(firstDevSeedData.Addresses[0].Locality, Is.EqualTo("Toulouse"));
                Assert.That(firstDevSeedData.Addresses[0].Country, Is.EqualTo(countryId));
                Assert.That(firstDevSeedData.Countries, Has.Count.EqualTo(1));
                Assert.That(firstDevSeedData.Countries[0].Owner, Is.EqualTo(devForgeId));
                Assert.That(firstDevSeedData.PackageTypes, Has.Count.EqualTo(1));
                Assert.That(firstDevSeedData.PackageTypes[0].Owner, Is.EqualTo(devForgeId));
                Assert.That(firstDevSeedData.Licenses, Has.Count.EqualTo(1));
                Assert.That(firstDevSeedData.Licenses[0].SpdxIdentifier, Is.EqualTo("MIT"));
                Assert.That(referenceData.Countries[0].Owner, Is.EqualTo(referenceForgeId));
                Assert.That(referenceData.PackageTypes[0].Owner, Is.EqualTo(referenceForgeId));
                Assert.That(firstDevSeedData.AccountRoles, Has.Count.EqualTo(2));
                Assert.That(firstDevSeedData.AccountRoles[adminAccountId], Is.EquivalentTo([RoleKind.InstallationAdministrator, RoleKind.Account]));
                Assert.That(secondDevSeedData, Is.SameAs(firstDevSeedData));
            }

            // Case 2: Missing companion seed-roles.json throws FileNotFoundException
            var noRolesDirectory = Path.Combine(this.tempDirectory, "no-roles");
            Directory.CreateDirectory(noRolesDirectory);
            var noRolesDevPath = Path.Combine(noRolesDirectory, "seed-dev.json");
            WriteSeedFile(noRolesDevPath, devThings);

            var noRolesProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = noRolesDevPath, RolesFilePath = Path.Combine(noRolesDirectory, "seed-roles.json") }));
            Assert.That(() => noRolesProvider.GetDevSeedData(), Throws.TypeOf<FileNotFoundException>());

            // Case 3: Missing DevFilePath does not throw in constructor (lazy) and throws FileNotFoundException on GetDevSeedData
            var missingDevFilePath = Path.Combine(this.tempDirectory, "missing-dev.json");
            SeedDataProvider? missingDevProvider = null;
            Assert.That(() => missingDevProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = missingDevFilePath })), Throws.Nothing);
            Assert.That(() => missingDevProvider!.GetDevSeedData(), Throws.TypeOf<FileNotFoundException>());

            // Case 4: Invalid seed-dev.json throws JsonException
            var invalidDevPath = Path.Combine(this.tempDirectory, "invalid-dev.json");
            File.WriteAllText(invalidDevPath, "{ invalid");
            var invalidDevProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = invalidDevPath }));
            Assert.That(() => invalidDevProvider.GetDevSeedData(), Throws.InstanceOf<JsonException>());

            // Case 5: Zero or multiple Forge entities in seed-dev.json throw InvalidOperationException
            var zeroForgePath = Path.Combine(this.tempDirectory, "zero-forge.json");
            WriteSeedFile(zeroForgePath, [new Account { Id = adminAccountId, Owner = devForgeId, Name = "Alice Admin", ShortName = "alice-admin", Email = "alice@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE }]);
            var zeroForgeProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = zeroForgePath }));
            Assert.That(() => zeroForgeProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>());

            var multipleForgePath = Path.Combine(this.tempDirectory, "multiple-forge.json");
            WriteSeedFile(multipleForgePath, [new Forge { Id = devForgeId, Name = "Forge 1", ShortName = "forge-1" }, new Forge { Id = Guid.NewGuid(), Name = "Forge 2", ShortName = "forge-2" }]);
            var multipleForgeProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = multipleForgePath }));
            Assert.That(() => multipleForgeProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>());

            // Case 6: Invalid companion seed-roles.json (malformed JSON and unknown role value) throws JsonException
            var invalidRolesSyntaxDirectory = Path.Combine(this.tempDirectory, "invalid-roles-syntax");
            Directory.CreateDirectory(invalidRolesSyntaxDirectory);
            var invalidRolesSyntaxDevPath = Path.Combine(invalidRolesSyntaxDirectory, "seed-dev.json");
            WriteSeedFile(invalidRolesSyntaxDevPath, devThings);
            var invalidRolesSyntaxRolesPath = Path.Combine(invalidRolesSyntaxDirectory, "seed-roles.json");
            File.WriteAllText(invalidRolesSyntaxRolesPath, "{ invalid");
            var invalidRolesSyntaxProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = invalidRolesSyntaxDevPath, RolesFilePath = invalidRolesSyntaxRolesPath }));
            Assert.That(() => invalidRolesSyntaxProvider.GetDevSeedData(), Throws.InstanceOf<JsonException>());

            var invalidRoleValueDirectory = Path.Combine(this.tempDirectory, "invalid-role-value");
            Directory.CreateDirectory(invalidRoleValueDirectory);
            var invalidRoleValueDevPath = Path.Combine(invalidRoleValueDirectory, "seed-dev.json");
            WriteSeedFile(invalidRoleValueDevPath, devThings);
            var invalidRoleValueRolesPath = Path.Combine(invalidRoleValueDirectory, "seed-roles.json");
            File.WriteAllText(invalidRoleValueRolesPath, JsonSerializer.Serialize(new Dictionary<Guid, string[]> { { adminAccountId, ["UnknownRole"] } }));
            var invalidRoleValueProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = invalidRoleValueDevPath, RolesFilePath = invalidRoleValueRolesPath }));
            Assert.That(() => invalidRoleValueProvider.GetDevSeedData(), Throws.InstanceOf<JsonException>());

            // Case 7: Role mappings that refer to an unknown account (including Guid.Empty), accounts without a role mapping, or null role lists throw InvalidOperationException
            var unknownAccountRolesPath = Path.Combine(validDirectory, "unknown-account-roles.json");
            File.WriteAllText(unknownAccountRolesPath, JsonSerializer.Serialize(new Dictionary<Guid, string[]> { { adminAccountId, [nameof(RoleKind.Account)] }, { memberAccountId, [nameof(RoleKind.Account)] }, { Guid.NewGuid(), [nameof(RoleKind.Account)] } }));
            var unknownAccountRolesProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = validDevPath, RolesFilePath = unknownAccountRolesPath }));
            Assert.That(() => unknownAccountRolesProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("undefined"));

            var emptyGuidAccountRolesPath = Path.Combine(validDirectory, "empty-guid-account-roles.json");
            File.WriteAllText(emptyGuidAccountRolesPath, JsonSerializer.Serialize(new Dictionary<Guid, string[]> { { adminAccountId, [nameof(RoleKind.Account)] }, { memberAccountId, [nameof(RoleKind.Account)] }, { Guid.Empty, [nameof(RoleKind.Account)] } }));
            var emptyGuidAccountRolesProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = validDevPath, RolesFilePath = emptyGuidAccountRolesPath }));
            Assert.That(() => emptyGuidAccountRolesProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("undefined"));

            var unmappedAccountRolesPath = Path.Combine(validDirectory, "unmapped-account-roles.json");
            File.WriteAllText(unmappedAccountRolesPath, JsonSerializer.Serialize(new Dictionary<Guid, string[]> { { adminAccountId, [nameof(RoleKind.Account)] } }));
            var unmappedAccountRolesProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = validDevPath, RolesFilePath = unmappedAccountRolesPath }));
            Assert.That(() => unmappedAccountRolesProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("bob-member"));

            var nullRoleListPath = Path.Combine(validDirectory, "null-role-list.json");
            File.WriteAllText(nullRoleListPath, JsonSerializer.Serialize(new Dictionary<Guid, string[]?> { { adminAccountId, [nameof(RoleKind.Account)] }, { memberAccountId, null } }));
            var nullRoleListProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = validDevPath, RolesFilePath = nullRoleListPath }));
            Assert.That(() => nullRoleListProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>().With.Message.Contains("bob-member"));

            // Case 8: Forge with empty administrators, administrator matching no seeded account, or no seeded accounts throws InvalidOperationException
            var emptyAdminsDevPath = Path.Combine(validDirectory, "empty-admins-dev.json");
            WriteSeedFile(emptyAdminsDevPath, [new Forge { Id = devForgeId, Name = "Custom Forge", ShortName = "custom-forge", Administrator = [], Account = [adminAccountId] }, new Account { Id = adminAccountId, Owner = devForgeId, Name = "Alice Admin", ShortName = "alice-admin", Email = "alice@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE }]);
            var emptyAdminsProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = emptyAdminsDevPath, RolesFilePath = companionRolesPath }));
            Assert.That(() => emptyAdminsProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>());

            var unmatchedAdminDevPath = Path.Combine(validDirectory, "unmatched-admin-dev.json");
            WriteSeedFile(unmatchedAdminDevPath, [new Forge { Id = devForgeId, Name = "Custom Forge", ShortName = "custom-forge", Administrator = [Guid.NewGuid()], Account = [adminAccountId, memberAccountId] }, new Account { Id = adminAccountId, Owner = devForgeId, Name = "Alice Admin", ShortName = "alice-admin", Email = "alice@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE }, new Account { Id = memberAccountId, Owner = devForgeId, Name = "Bob Member", ShortName = "bob-member", Email = "bob@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE }]);
            var unmatchedAdminProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = unmatchedAdminDevPath, RolesFilePath = companionRolesPath }));
            Assert.That(() => unmatchedAdminProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>());

            var noAccountsDevPath = Path.Combine(validDirectory, "no-accounts-dev.json");
            WriteSeedFile(noAccountsDevPath, [new Forge { Id = devForgeId, Name = "Custom Forge", ShortName = "custom-forge", Administrator = [adminAccountId], Account = [] }]);
            var noAccountsProvider = new SeedDataProvider(Options.Create(new SeedOptions { ReferenceFilePath = validReferencePath, DevFilePath = noAccountsDevPath, RolesFilePath = companionRolesPath }));
            Assert.That(() => noAccountsProvider.GetDevSeedData(), Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void VerifyGetArtifactFilePath()
        {
            var absoluteArtifactPath = Path.Combine(this.tempDirectory, "custom", "model.kpar");
            var absoluteProvider = new SeedDataProvider(Options.Create(new SeedOptions { ArtifactFilePath = absoluteArtifactPath }));

            var relativeArtifactPath = Path.Combine("relative-seed-dir", "model.kpar");
            var relativeProvider = new SeedDataProvider(Options.Create(new SeedOptions { ArtifactFilePath = relativeArtifactPath }));

            var defaultProvider = new SeedDataProvider(Options.Create(new SeedOptions()));
            var emptyProvider = new SeedDataProvider(Options.Create(new SeedOptions { ArtifactFilePath = string.Empty }));

            var cwdDirectory = Path.Combine(this.tempDirectory, "cwd-seed");
            Directory.CreateDirectory(cwdDirectory);
            var cwdArtifactFilePath = Path.Combine(cwdDirectory, "model.kpar");
            File.WriteAllText(cwdArtifactFilePath, string.Empty);
            var originalCurrentDirectory = Directory.GetCurrentDirectory();
            string cwdResolvedArtifactPath;

            try
            {
                Directory.SetCurrentDirectory(this.tempDirectory);
                var cwdProvider = new SeedDataProvider(Options.Create(new SeedOptions { ArtifactFilePath = Path.Combine("cwd-seed", "model.kpar") }));
                cwdResolvedArtifactPath = cwdProvider.GetArtifactFilePath();
            }
            finally
            {
                Directory.SetCurrentDirectory(originalCurrentDirectory);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(absoluteProvider.GetArtifactFilePath(), Is.EqualTo(absoluteArtifactPath));
                Assert.That(relativeProvider.GetArtifactFilePath(), Is.EqualTo(Path.Combine(AppContext.BaseDirectory, relativeArtifactPath)));
                Assert.That(defaultProvider.GetArtifactFilePath(), Is.EqualTo(Path.Combine(AppContext.BaseDirectory, "Data", "Resources", "seed_model.kpar")));
                Assert.That(() => emptyProvider.GetArtifactFilePath(), Throws.InstanceOf<ArgumentException>());
                Assert.That(cwdResolvedArtifactPath, Is.EqualTo(cwdArtifactFilePath));
            }
        }

        [Test]
        public void VerifyCommittedSeedResources()
        {
            var provider = new SeedDataProvider(Options.Create(new SeedOptions()));
            var referenceData = provider.GetReferenceData();
            var devSeedData = provider.GetDevSeedData();
            var artifactFilePath = provider.GetArtifactFilePath();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(referenceData.Countries, Is.Not.Empty);
                Assert.That(referenceData.PackageTypes, Is.Not.Empty);
                Assert.That(referenceData.Licenses, Is.Not.Empty);
                Assert.That(devSeedData.Forge, Is.Not.Null);
                Assert.That(devSeedData.Countries, Is.Not.Empty);
                Assert.That(devSeedData.PackageTypes, Is.Not.Empty);
                Assert.That(devSeedData.Licenses, Is.Not.Empty);
                Assert.That(devSeedData.Accounts, Is.Not.Empty);
                Assert.That(devSeedData.Accounts, Has.All.Property(nameof(IScope.Origin)).EqualTo("local"));
                Assert.That(devSeedData.AccountRoles, Is.Not.Empty);
                Assert.That(devSeedData.Organizations, Is.Not.Empty);
                Assert.That(devSeedData.Organizations, Has.All.Property(nameof(IScope.Origin)).EqualTo("local"));
                Assert.That(devSeedData.Addresses, Is.Not.Empty);
                Assert.That(devSeedData.Packages, Is.Not.Empty);
                Assert.That(devSeedData.PackageVersions, Is.Not.Empty);
                Assert.That(File.Exists(artifactFilePath), Is.True);
            }
        }

        private static void WriteSeedFile(string filePath, IEnumerable<IThing> things)
        {
            using var stream = File.Create(filePath);
            new Serializer().Serialize(things, stream, new JsonWriterOptions { Indented = true });
        }
    }
}
