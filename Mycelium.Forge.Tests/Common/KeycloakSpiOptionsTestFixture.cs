// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakSpiOptionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Common
{
    using Mycelium.Forge.Common;

    [TestFixture]
    public class KeycloakSpiOptionsTestFixture
    {
        [Test]
        public void VerifyIsApiKeyValid()
        {
            var configuredOptions = new KeycloakSpiOptions { ApiKey = "secret-api-key-123" };
            var emptyOptions = new KeycloakSpiOptions { ApiKey = string.Empty };
            var nullOptions = new KeycloakSpiOptions { ApiKey = null! };

            using (Assert.EnterMultipleScope())
            {
                Assert.That(configuredOptions.IsApiKeyValid("secret-api-key-123"), Is.True);
                Assert.That(configuredOptions.IsApiKeyValid("wrong-api-key-1234"), Is.False);
                Assert.That(configuredOptions.IsApiKeyValid("secret-api-key-124"), Is.False);
                Assert.That(configuredOptions.IsApiKeyValid(string.Empty), Is.False);
                Assert.That(configuredOptions.IsApiKeyValid(null!), Is.False);
                Assert.That(emptyOptions.IsApiKeyValid("secret-api-key-123"), Is.False);
                Assert.That(emptyOptions.IsApiKeyValid(string.Empty), Is.False);
                Assert.That(nullOptions.IsApiKeyValid("secret-api-key-123"), Is.False);
            }
        }
    }
}
