// ------------------------------------------------------------------------------------------------
// <copyright file="SeedDataTestFixture.cs" company="Starion Group S.A.">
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
    using System.Linq;
    using System.Text.Json;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Data;
    using Mycelium.Forge.Serializer.Json;

    [TestFixture]
    public class SeedDataTestFixture
    {
        private string tempDirectory;

        [SetUp]
        public void SetUp()
        {
            this.tempDirectory = Path.Combine(Path.GetTempPath(), $"SeedDataTests_{Guid.NewGuid():N}");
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
        public void VerifyLoad()
        {
            var forgeId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var accountId = Guid.Parse("22222222-2222-2222-2222-222222222222");
            var licenseId = Guid.Parse("33333333-3333-3333-3333-333333333333");

            List<IThing> things =
            [
                new Forge { Id = forgeId, Name = "Test Forge", ShortName = "test-forge", Administrator = [accountId], Account = [accountId] },
                new Account { Id = accountId, Owner = forgeId, Name = "Test User", ShortName = "test-user", Email = "test@example.com", Origin = "local", Status = ScopeStatusKind.ACTIVE },
                new License { Id = licenseId, Name = "MIT License", SpdxIdentifier = "MIT", LicenseText = "MIT text" }
            ];

            var validFilePath = Path.Combine(this.tempDirectory, "seed.json");

            using (var stream = File.Create(validFilePath))
            {
                new Serializer().Serialize(things, stream, new JsonWriterOptions { Indented = true });
            }

            var loaded = SeedData.Load(validFilePath);
            var loadedForge = loaded.OfType<Forge>().Single();
            var loadedAccount = loaded.OfType<Account>().Single();
            var loadedLicense = loaded.OfType<License>().Single();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(loaded, Has.Count.EqualTo(3));
                Assert.That(loadedForge.Id, Is.EqualTo(forgeId));
                Assert.That(loadedForge.Name, Is.EqualTo("Test Forge"));
                Assert.That(loadedAccount.Id, Is.EqualTo(accountId));
                Assert.That(loadedAccount.ShortName, Is.EqualTo("test-user"));
                Assert.That(loadedLicense.Id, Is.EqualTo(licenseId));
                Assert.That(loadedLicense.SpdxIdentifier, Is.EqualTo("MIT"));
            }

            var missingFilePath = Path.Combine(this.tempDirectory, "missing.json");
            Assert.That(() => SeedData.Load(missingFilePath), Throws.TypeOf<FileNotFoundException>());

            var invalidFilePath = Path.Combine(this.tempDirectory, "invalid.json");
            File.WriteAllText(invalidFilePath, "{ invalid");
            Assert.That(() => SeedData.Load(invalidFilePath), Throws.InstanceOf<JsonException>());
        }
    }
}
