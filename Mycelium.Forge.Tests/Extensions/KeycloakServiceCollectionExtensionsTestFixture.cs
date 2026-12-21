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
    using System.Collections.Generic;
    using System.Net.Http;

    using Autofac.Extensions.DependencyInjection;

    using Duende.AccessTokenManagement;

    using Microsoft.Extensions.Configuration;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Hosting;
    using Microsoft.Extensions.Options;

    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Services.Keycloak;

    [TestFixture]
    public class KeycloakServiceCollectionExtensionsTestFixture
    {
        [Test]
        public void VerifyAddKeycloakUserSync()
        {
            // Case 1: Null argument guards
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => KeycloakServiceCollectionExtensions.AddKeycloakUserSync(null!, configuration), Throws.InstanceOf<ArgumentNullException>());
                Assert.That(() => services.AddKeycloakUserSync(null!), Throws.InstanceOf<ArgumentNullException>());
            }

            // Case 2: Invalid KeycloakSyncOptions configurations fail startup validation
            Dictionary<string, string?>[] invalidConfigs =
            [
                new() { { "Keycloak:BaseUrl", "   " }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", "forge-sync" }, { "Keycloak:ClientSecret", "secret" } },
                new() { { "Keycloak:BaseUrl", "not-a-uri" }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", "forge-sync" }, { "Keycloak:ClientSecret", "secret" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "   " }, { "Keycloak:ClientId", "forge-sync" }, { "Keycloak:ClientSecret", "secret" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", "   " }, { "Keycloak:ClientSecret", "secret" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", "forge-sync" }, { "Keycloak:ClientSecret", "   " } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", new string('a', 1025) }, { "Keycloak:ClientSecret", "secret" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:ClientId", "forge-sync" }, { "Keycloak:ClientSecret", new string('a', 1025) } }
            ];

            foreach (var invalidConfig in invalidConfigs)
            {
                var invalidConfiguration = new ConfigurationBuilder().AddInMemoryCollection(invalidConfig).Build();
                var validationServices = new ServiceCollection();
                validationServices.AddLogging();
                validationServices.AddKeycloakUserSync(invalidConfiguration);

                using var serviceProvider = validationServices.BuildServiceProvider();
                var startupValidator = serviceProvider.GetRequiredService<IStartupValidator>();
                Assert.That(startupValidator.Validate, Throws.InstanceOf<OptionsValidationException>());
            }

            // Case 3: Valid configuration resolves through Autofac, configures dedicated back-channel timeout, and trims/escapes token client options
            var validConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Keycloak:BaseUrl", "  http://keycloak:8080/auth/  " },
                { "Keycloak:Realm", "  my realm/1  " },
                { "Keycloak:ClientId", "  forge-sync  " },
                { "Keycloak:ClientSecret", "  secret  " }
            }).Build();

            using var host = Host.CreateDefaultBuilder()
                .UseServiceProviderFactory(new AutofacServiceProviderFactory())
                .ConfigureServices(hostServices => hostServices.AddKeycloakUserSync(validConfiguration))
                .Build();

            var hostStartupValidator = host.Services.GetRequiredService<IStartupValidator>();
            var syncClient = host.Services.GetRequiredService<IKeycloakUserSyncClient>();
            var seedClient = host.Services.GetService<IKeycloakSeedClient>();
            var httpClientFactory = host.Services.GetRequiredService<IHttpClientFactory>();
            using var dedicatedBackChannelClient = httpClientFactory.CreateClient(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName);
            using var defaultBackChannelClient = httpClientFactory.CreateClient(ClientCredentialsTokenManagementDefaults.BackChannelHttpClientName);
            var tokenClientOptions = host.Services.GetRequiredService<IOptionsMonitor<ClientCredentialsClient>>().Get(KeycloakUserSyncClient.SyncTokenClientName);

            using (Assert.EnterMultipleScope())
            {
                Assert.That(hostStartupValidator.Validate, Throws.Nothing);
                Assert.That(syncClient, Is.InstanceOf<KeycloakUserSyncClient>());
                Assert.That(seedClient, Is.Null);
                Assert.That(dedicatedBackChannelClient.Timeout, Is.EqualTo(TimeSpan.FromSeconds(10)));
                Assert.That(defaultBackChannelClient.Timeout, Is.EqualTo(TimeSpan.FromSeconds(100)));
                Assert.That(tokenClientOptions.HttpClientName, Is.EqualTo(KeycloakUserSyncClient.SyncTokenBackChannelHttpClientName));
                Assert.That(tokenClientOptions.TokenEndpoint?.AbsoluteUri, Is.EqualTo("http://keycloak:8080/auth/realms/my%20realm%2F1/protocol/openid-connect/token"));
                Assert.That(tokenClientOptions.ClientId, Is.EqualTo(ClientId.Parse("forge-sync")));
                Assert.That(tokenClientOptions.ClientSecret, Is.EqualTo(ClientSecret.Parse("secret")));
            }
        }

        [Test]
        public void VerifyAddKeycloakSeeder()
        {
            // Case 1: Null argument guards
            var services = new ServiceCollection();
            var configuration = new ConfigurationBuilder().Build();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(() => KeycloakServiceCollectionExtensions.AddKeycloakSeeder(null!, configuration), Throws.InstanceOf<ArgumentNullException>());
                Assert.That(() => services.AddKeycloakSeeder(null!), Throws.InstanceOf<ArgumentNullException>());
            }

            // Case 2: Invalid KeycloakSeedOptions configurations fail startup validation
            Dictionary<string, string?>[] invalidConfigs =
            [
                new() { { "Keycloak:BaseUrl", "   " }, { "Keycloak:Realm", "forge" }, { "Keycloak:AdminUsername", "admin" }, { "Keycloak:AdminPassword", "adminpassword" } },
                new() { { "Keycloak:BaseUrl", "not-a-uri" }, { "Keycloak:Realm", "forge" }, { "Keycloak:AdminUsername", "admin" }, { "Keycloak:AdminPassword", "adminpassword" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "   " }, { "Keycloak:AdminUsername", "admin" }, { "Keycloak:AdminPassword", "adminpassword" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:AdminUsername", "   " }, { "Keycloak:AdminPassword", "adminpassword" } },
                new() { { "Keycloak:BaseUrl", "http://localhost:8080/" }, { "Keycloak:Realm", "forge" }, { "Keycloak:AdminUsername", "admin" }, { "Keycloak:AdminPassword", "   " } }
            ];

            foreach (var invalidConfig in invalidConfigs)
            {
                var invalidConfiguration = new ConfigurationBuilder().AddInMemoryCollection(invalidConfig).Build();
                var validationServices = new ServiceCollection();
                validationServices.AddLogging();
                validationServices.AddKeycloakSeeder(invalidConfiguration);

                using var serviceProvider = validationServices.BuildServiceProvider();
                var startupValidator = serviceProvider.GetRequiredService<IStartupValidator>();
                Assert.That(startupValidator.Validate, Throws.InstanceOf<OptionsValidationException>());
            }

            // Case 3: Valid configuration resolves IKeycloakSeedClient through Autofac
            var validConfiguration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Keycloak:BaseUrl", "http://keycloak:8080/auth" },
                { "Keycloak:Realm", "forge" },
                { "Keycloak:AdminUsername", "admin" },
                { "Keycloak:AdminPassword", "adminpassword" }
            }).Build();

            using var host = Host.CreateDefaultBuilder()
                .UseServiceProviderFactory(new AutofacServiceProviderFactory())
                .ConfigureServices(hostServices => hostServices.AddKeycloakSeeder(validConfiguration))
                .Build();

            var hostStartupValidator = host.Services.GetRequiredService<IStartupValidator>();
            var seedClient = host.Services.GetRequiredService<IKeycloakSeedClient>();
            var syncClient = host.Services.GetService<IKeycloakUserSyncClient>();

            using (Assert.EnterMultipleScope())
            {
                Assert.That(hostStartupValidator.Validate, Throws.Nothing);
                Assert.That(seedClient, Is.InstanceOf<KeycloakSeedClient>());
                Assert.That(syncClient, Is.Null);
            }
        }
    }
}
