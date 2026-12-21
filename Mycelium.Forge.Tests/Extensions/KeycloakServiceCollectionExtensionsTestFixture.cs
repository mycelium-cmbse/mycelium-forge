// ------------------------------------------------------------------------------------------------
// <copyright file="KeycloakServiceCollectionExtensionsTestFixture.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.Tests.Extensions
{
    using System;

    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;

    using Mycelium.Forge.Extensions;

    [TestFixture]
    public class KeycloakServiceCollectionExtensionsTestFixture
    {
        [Test]
        public void VerifyAddKeycloakUserSync()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => KeycloakServiceCollectionExtensions.AddKeycloakUserSync(null!, configuration), Throws.InstanceOf<ArgumentNullException>());
                Assert.That(() => services.AddKeycloakUserSync(null!), Throws.InstanceOf<ArgumentNullException>());
            }
        }

        [Test]
        public void VerifyAddKeycloakSeeder()
        {
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => KeycloakServiceCollectionExtensions.AddKeycloakSeeder(null!, configuration), Throws.InstanceOf<ArgumentNullException>());
                Assert.That(() => services.AddKeycloakSeeder(null!), Throws.InstanceOf<ArgumentNullException>());
            }
        }
    }
}
