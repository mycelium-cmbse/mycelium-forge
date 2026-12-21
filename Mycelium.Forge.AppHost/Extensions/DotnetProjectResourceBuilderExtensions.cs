// ------------------------------------------------------------------------------------------------
// <copyright file="DotnetProjectResourceBuilderExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.AppHost.Extensions
{
    using System.Diagnostics.CodeAnalysis;

    using Aspire.Hosting;
    using Aspire.Hosting.ApplicationModel;
    using Aspire.Hosting.Docker.Resources.ComposeNodes;
    using Aspire.Hosting.Dotnet;

    /// <summary>
    /// Provides extension methods for <see cref="IResourceBuilder{DotnetProjectResource}" /> to configure Forge project
    /// resources.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static class DotnetProjectResourceBuilderExtensions
    {
        /// <param name="project">The <see cref="IResourceBuilder{DotnetProjectResource}" /> to configure.</param>
        extension(IResourceBuilder<DotnetProjectResource> project)
        {
            /// <summary>
            /// Adds the <c>DatabaseConnection</c> settings Forge uses to reach the given PostgreSQL server.
            /// </summary>
            /// <param name="postgres">The PostgreSQL server the resource connects to.</param>
            /// <param name="username">The database username parameter.</param>
            /// <param name="password">The database password parameter.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithDatabaseEnvironment(IResourceBuilder<PostgresServerResource> postgres, IResourceBuilder<ParameterResource> username, IResourceBuilder<ParameterResource> password)
            {
                return project
                    .WithEnvironment("DatabaseConnection__Host", postgres.GetEndpoint("tcp").Property(EndpointProperty.Host))
                    .WithEnvironment("DatabaseConnection__Port", postgres.GetEndpoint("tcp").Property(EndpointProperty.Port))
                    .WithEnvironment("DatabaseConnection__Database", AppHostConstants.ForgeDatabase)
                    .WithEnvironment("DatabaseConnection__Username", username)
                    .WithEnvironment("DatabaseConnection__Password", password);
            }

            /// <summary>
            /// Adds the <c>ArtifactStore</c> settings Forge and the seeder use to reach the Garage S3-compatible store.
            /// </summary>
            /// <param name="garage">The Garage container resource.</param>
            /// <param name="storageAccessKey">The Garage S3 access key parameter.</param>
            /// <param name="storageSecretKey">The Garage S3 secret key parameter.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithArtifactStoreEnvironment(IResourceBuilder<ContainerResource> garage, IResourceBuilder<ParameterResource> storageAccessKey, IResourceBuilder<ParameterResource> storageSecretKey)
            {
                return project
                    .WithEnvironment("ArtifactStore__ServiceUrl", garage.GetEndpoint("s3"))
                    .WithEnvironment("ArtifactStore__Region", "garage")
                    .WithEnvironment("ArtifactStore__BucketName", "forge-artefacts")
                    .WithEnvironment("ArtifactStore__AccessKey", storageAccessKey)
                    .WithEnvironment("ArtifactStore__SecretKey", storageSecretKey)
                    .WithEnvironment("ArtifactStore__ForcePathStyle", "true");
            }

            /// <summary>
            /// Configures the migrator service for Docker Compose publishing.
            /// </summary>
            /// <param name="builder">The distributed application builder.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithMigratorPublishConfiguration(IDistributedApplicationBuilder builder)
            {
                if (builder.ExecutionContext.IsPublishMode)
                {
                    project.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production");
                }

                return project.PublishAsDockerComposeService((_, service) => { service.DependsOn[AppHostConstants.Postgres].Condition = ServiceConditionConstants.ServiceHealthy; });
            }

            /// <summary>
            /// Configures the baseline seeder service for Docker Compose publishing.
            /// </summary>
            /// <param name="builder">The distributed application builder.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithSeederPublishConfiguration(IDistributedApplicationBuilder builder)
            {
                if (builder.ExecutionContext.IsPublishMode)
                {
                    project.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production");
                }

                return project.PublishAsDockerComposeService((_, service) =>
                {
                    service.DependsOn[AppHostConstants.Migrator] = new ServiceDependency
                    {
                        Condition = ServiceConditionConstants.ServiceCompletedSuccessfully
                    };

                    service.DependsOn[AppHostConstants.Postgres] = new ServiceDependency
                    {
                        Condition = ServiceConditionConstants.ServiceHealthy
                    };

                    service.DependsOn[AppHostConstants.Keycloak] = new ServiceDependency
                    {
                        Condition = ServiceConditionConstants.ServiceHealthy
                    };
                });
            }

            /// <summary>
            /// Adds the <c>Keycloak</c> administration settings used by the seeder to reach Keycloak's Admin REST API.
            /// </summary>
            /// <param name="isPublish">
            /// <see langword="true" /> when publishing the Docker Compose manifest (uses the internal container endpoint);
            /// <see langword="false" /> for local run mode (uses <see cref="AppHostConstants.DevelopmentKeycloakPublicUrl" />).
            /// </param>
            /// <param name="keycloakAdminPassword">The Keycloak administrator password parameter.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithKeycloakAdminEnvironment(bool isPublish, IResourceBuilder<ParameterResource> keycloakAdminPassword)
            {
                return project
                    .WithEnvironment("Keycloak__BaseUrl", ResolveKeycloakBaseUrl(isPublish))
                    .WithEnvironment("Keycloak__Realm", "forge")
                    .WithEnvironment("Keycloak__AdminUsername", AppHostConstants.DefaultAdminUsername)
                    .WithEnvironment("Keycloak__AdminPassword", keycloakAdminPassword);
            }

            /// <summary>
            /// Adds the <c>Keycloak</c> runtime synchronization settings used by Forge to authenticate with the <c>forge-sync</c> service-account client.
            /// </summary>
            /// <param name="isPublish">
            /// <see langword="true" /> when publishing the Docker Compose manifest (uses the internal container endpoint);
            /// <see langword="false" /> for local run mode (uses <see cref="AppHostConstants.DevelopmentKeycloakPublicUrl" />).
            /// </param>
            /// <param name="syncClientSecret">The <c>forge-sync</c> confidential client secret parameter.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithKeycloakSyncEnvironment(bool isPublish, IResourceBuilder<ParameterResource> syncClientSecret)
            {
                return project
                    .WithEnvironment("Keycloak__BaseUrl", ResolveKeycloakBaseUrl(isPublish))
                    .WithEnvironment("Keycloak__Realm", "forge")
                    .WithEnvironment("Keycloak__ClientId", "forge-sync")
                    .WithEnvironment("Keycloak__ClientSecret", syncClientSecret);
            }

            /// <summary>
            /// Configures the Forge application service for run mode or Docker Compose publishing mode.
            /// </summary>
            /// <param name="builder">The distributed application builder.</param>
            /// <param name="keycloakPublicUrlParameter">The publish-mode parameter representing the public Keycloak URL.</param>
            /// <param name="verifyEmailParameter">The publish-mode parameter controlling whether email changes are enabled.</param>
            /// <param name="syncClientSecret">The <c>forge-sync</c> confidential client secret parameter.</param>
            /// <param name="migrator">The migrator project resource builder.</param>
            /// <param name="seeder">The seeder project resource builder.</param>
            /// <returns>The configured <see cref="IResourceBuilder{DotnetProjectResource}" /> instance.</returns>
            public IResourceBuilder<DotnetProjectResource> WithForgeEnvironmentAndPublishConfiguration(IDistributedApplicationBuilder builder, IResourceBuilder<ParameterResource> keycloakPublicUrlParameter, IResourceBuilder<ParameterResource> verifyEmailParameter, IResourceBuilder<ParameterResource> syncClientSecret, IResourceBuilder<DotnetProjectResource> migrator, IResourceBuilder<DotnetProjectResource> seeder)
            {
                project.WithKeycloakSyncEnvironment(builder.ExecutionContext.IsPublishMode, syncClientSecret);

                if (builder.ExecutionContext.IsPublishMode)
                {
                    var reverseProxyKnownNetwork = builder.AddParameter("reverse-proxy-known-network");

                    project.WithEnvironment("ASPNETCORE_ENVIRONMENT", "Production")
                        .WithEnvironment("ReverseProxy__KnownNetwork", reverseProxyKnownNetwork)
                        .WithEnvironment("Authentication__Authority", $"{keycloakPublicUrlParameter}/realms/forge")
                        .WithEnvironment("Authentication__MetadataAddress", $"http://{AppHostConstants.Keycloak}:8080/realms/forge/.well-known/openid-configuration")
                        .WithEnvironment("Authentication__AllowEmailChange", verifyEmailParameter)
                        .WaitForCompletion(migrator)
                        .WaitForCompletion(seeder);
                }
                else
                {
                    project.WithEnvironment("Authentication__Authority", $"{AppHostConstants.DevelopmentKeycloakPublicUrl}/realms/forge")
                        .WithEnvironment("Authentication__AllowEmailChange", "true")
                        .WaitForCompletion(seeder);
                }

                return project.PublishAsDockerComposeService((_, service) =>
                {
                    service.Restart = "unless-stopped";
                    service.Ports = ["127.0.0.1:${APP_PORT:-8080}:8080"];

                    service.DependsOn[AppHostConstants.Migrator] = new ServiceDependency
                    {
                        Condition = ServiceConditionConstants.ServiceCompletedSuccessfully
                    };

                    service.DependsOn[AppHostConstants.Seeder] = new ServiceDependency
                    {
                        Condition = ServiceConditionConstants.ServiceCompletedSuccessfully
                    };

                    service.DependsOn[AppHostConstants.Garage].Condition = ServiceConditionConstants.ServiceHealthy;
                    service.DependsOn[AppHostConstants.Keycloak].Condition = ServiceConditionConstants.ServiceHealthy;
                });
            }
        }

        /// <summary>
        /// Resolves the Keycloak base URL for the current execution mode.
        /// </summary>
        /// <param name="isPublish">
        /// <see langword="true" /> when publishing the Docker Compose manifest; <see langword="false" /> for local run mode.
        /// </param>
        /// <returns>The Keycloak base URL string.</returns>
        private static string ResolveKeycloakBaseUrl(bool isPublish)
        {
            return isPublish
                ? $"http://{AppHostConstants.Keycloak}:8080"
                : AppHostConstants.DevelopmentKeycloakPublicUrl;
        }
    }
}
