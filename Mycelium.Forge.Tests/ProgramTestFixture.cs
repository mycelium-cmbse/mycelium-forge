// ------------------------------------------------------------------------------------------------
// <copyright file="ProgramTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests
{
    using System;
    using System.IO;
    using System.Threading;
    using System.Threading.Tasks;

    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Options;

    using Moq;

    using Mycelium.Forge.Data;

    [TestFixture]
    public class ProgramTestFixture
    {
        [Test]
        public async Task VerifyMain()
        {
            var originalError = Console.Error;
            await using var prodErrorWriter = new StringWriter();
            await using var devExtraErrorWriter = new StringWriter();
            int prodResult;
            int devExtraResult;

            try
            {
                Console.SetError(prodErrorWriter);
                prodResult = await Program.Main(["seed", "prod"]);

                Console.SetError(devExtraErrorWriter);
                devExtraResult = await Program.Main(["seed", "dev", "extra"]);
            }
            finally
            {
                Console.SetError(originalError);
            }

            using (Assert.EnterMultipleScope())
            {
                Assert.That(prodResult, Is.EqualTo(1));
                Assert.That(prodErrorWriter.ToString(), Does.Contain("Unknown seed command"));
                Assert.That(devExtraResult, Is.EqualTo(1));
                Assert.That(devExtraErrorWriter.ToString(), Does.Contain("Unknown seed command"));
            }
        }

        [Test]
        public async Task VerifyRunAsync()
        {
            // Case 1: "seed" calls SeedAsync on both seeders and never SeedDevAsync
            var baselineDatabaseSeeder = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var baselineKeycloakSeeder = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);
            baselineDatabaseSeeder.Setup(x => x.SeedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            baselineKeycloakSeeder.Setup(x => x.SeedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var baselineResult = await Program.RunAsync(["seed", "--Keycloak:BaseUrl=http://127.0.0.1:1", "--Keycloak:Realm=forge", "--Keycloak:AdminUsername=admin", "--Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, baselineDatabaseSeeder.Object, baselineKeycloakSeeder.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(baselineResult, Is.Zero);
                baselineDatabaseSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Once);
                baselineDatabaseSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Never);
                baselineKeycloakSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Once);
                baselineKeycloakSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Never);
            }

            // Case 2: "seed dev" calls SeedDevAsync on both seeders and never SeedAsync
            var devDatabaseSeeder = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var devKeycloakSeeder = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);
            devDatabaseSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            devKeycloakSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var devResult = await Program.RunAsync(["seed", "dev", "--Keycloak:BaseUrl=http://127.0.0.1:1", "--Keycloak:Realm=forge", "--Keycloak:AdminUsername=admin", "--Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, devDatabaseSeeder.Object, devKeycloakSeeder.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(devResult, Is.Zero);
                devDatabaseSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
                devDatabaseSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Never);
                devKeycloakSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
                devKeycloakSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Never);
            }

            // Case 3: Database seeder returning false skips Keycloak seeder and returns 1
            var failingDatabaseSeeder = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var skippedKeycloakSeeder = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);
            failingDatabaseSeeder.Setup(x => x.SeedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var databaseFailureResult = await Program.RunAsync(["seed", "--Keycloak:BaseUrl=http://127.0.0.1:1", "--Keycloak:Realm=forge", "--Keycloak:AdminUsername=admin", "--Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, failingDatabaseSeeder.Object, skippedKeycloakSeeder.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(databaseFailureResult, Is.EqualTo(1));
                failingDatabaseSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Once);
                skippedKeycloakSeeder.VerifyNoOtherCalls();
            }

            // Case 4: Keycloak seeder returning false returns 1
            var succeedingDatabaseSeeder = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var failingKeycloakSeeder = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);
            succeedingDatabaseSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            failingKeycloakSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(false);

            var keycloakFailureResult = await Program.RunAsync(["seed", "dev", "--Keycloak:BaseUrl=http://127.0.0.1:1", "--Keycloak:Realm=forge", "--Keycloak:AdminUsername=admin", "--Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, succeedingDatabaseSeeder.Object, failingKeycloakSeeder.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(keycloakFailureResult, Is.EqualTo(1));
                succeedingDatabaseSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
                failingKeycloakSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
            }

            // Case 5: Prefixless key=value configuration arguments do not break "seed" or "seed dev" command matching
            var keyValueDatabaseSeeder = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var keyValueKeycloakSeeder = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);
            keyValueDatabaseSeeder.Setup(x => x.SeedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            keyValueKeycloakSeeder.Setup(x => x.SeedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            keyValueDatabaseSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);
            keyValueKeycloakSeeder.Setup(x => x.SeedDevAsync(It.IsAny<CancellationToken>())).ReturnsAsync(true);

            var keyValueBaselineResult = await Program.RunAsync(["seed", "Seed:DevFilePath=custom.json", "Keycloak:BaseUrl=http://127.0.0.1:1", "Keycloak:Realm=forge", "Keycloak:AdminUsername=admin", "Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, keyValueDatabaseSeeder.Object, keyValueKeycloakSeeder.Object));
            var keyValueDevResult = await Program.RunAsync(["seed", "dev", "Seed:DevFilePath=custom.json", "Keycloak:BaseUrl=http://127.0.0.1:1", "Keycloak:Realm=forge", "Keycloak:AdminUsername=admin", "Keycloak:AdminPassword=admin"], services => ConfigureMockSeeders(services, keyValueDatabaseSeeder.Object, keyValueKeycloakSeeder.Object));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(keyValueBaselineResult, Is.Zero);
                Assert.That(keyValueDevResult, Is.Zero);
                keyValueDatabaseSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Once);
                keyValueKeycloakSeeder.Verify(x => x.SeedAsync(It.IsAny<CancellationToken>()), Times.Once);
                keyValueDatabaseSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
                keyValueKeycloakSeeder.Verify(x => x.SeedDevAsync(It.IsAny<CancellationToken>()), Times.Once);
            }
        }

        [Test]
        public async Task VerifyRunSeedAsync()
        {
            string[] args =
            [
                "--DatabaseConfig:Host=127.0.0.1",
                "--DatabaseConfig:Port=1",
                "--Keycloak:BaseUrl=http://127.0.0.1:1",
                "--Keycloak:Realm=forge",
                "--Keycloak:AdminUsername=admin",
                "--Keycloak:AdminPassword=admin",
                "--ArtifactStore:ServiceUrl=http://127.0.0.1:1",
                "--ArtifactStore:AccessKey=test",
                "--ArtifactStore:SecretKey=test"
            ];

            var baselineResult = await Program.RunSeedAsync(args, false);
            var developmentResult = await Program.RunSeedAsync(args, true);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(baselineResult, Is.EqualTo(1));
                Assert.That(developmentResult, Is.EqualTo(1));
            }

            // Case 2: Invalid KeycloakSeedOptions fails startup validation before seeding runs
            var databaseSeederMock = new Mock<IDatabaseSeeder>(MockBehavior.Strict);
            var keycloakSeederMock = new Mock<IKeycloakUserSeeder>(MockBehavior.Strict);

            string[] invalidKeycloakArgs =
            [
                "--Keycloak:BaseUrl=http://127.0.0.1:1",
                "--Keycloak:Realm=forge",
                "--Keycloak:AdminUsername=admin",
                "--Keycloak:AdminPassword=   "
            ];

            using (Assert.EnterMultipleScope())
            {
                Assert.That(async () => await Program.RunSeedAsync(invalidKeycloakArgs, false, services => ConfigureMockSeeders(services, databaseSeederMock.Object, keycloakSeederMock.Object)), Throws.InstanceOf<OptionsValidationException>());
                databaseSeederMock.VerifyNoOtherCalls();
                keycloakSeederMock.VerifyNoOtherCalls();
            }
        }

        private static void ConfigureMockSeeders(IServiceCollection services, IDatabaseSeeder databaseSeeder, IKeycloakUserSeeder keycloakSeeder)
        {
            services.AddScoped(_ => databaseSeeder);
            services.AddScoped(_ => keycloakSeeder);
        }
    }
}
