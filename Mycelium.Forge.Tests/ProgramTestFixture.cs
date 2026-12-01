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
    using System.Threading.Tasks;

    [TestFixture]
    public class ProgramTestFixture
    {
        [Test]
        public async Task VerifyRunSeedAsync()
        {
            string[] args =
            [
                "--DatabaseConfig:Host=127.0.0.1",
                "--DatabaseConfig:Port=1",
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
        }
    }
}
