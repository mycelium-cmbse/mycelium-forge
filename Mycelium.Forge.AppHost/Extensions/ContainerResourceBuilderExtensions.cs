// ------------------------------------------------------------------------------------------------
// <copyright file="ContainerResourceBuilderExtensions.cs" company="Starion Group S.A.">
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
    using Aspire.Hosting.Docker.Resources.ServiceNodes;

    /// <summary>
    /// Provides extension methods for <see cref="IResourceBuilder{ContainerResource}" /> to configure container resources.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static class ContainerResourceBuilderExtensions
    {
        /// <summary>
        /// The Docker Compose project label used to group containers in Docker Desktop.
        /// </summary>
        private const string DockerComposeProjectLabel = "com.docker.compose.project=forge-aspire";

        /// <summary>
        /// The browser-facing URL of Forge in local development, matching the <c>http</c> launch profile of Mycelium.Forge.
        /// </summary>
        private const string DevelopmentForgePublicUrl = "http://localhost:5000";

        /// <param name="container">The <see cref="IResourceBuilder{ContainerResource}" /> to configure.</param>
        extension<T>(IResourceBuilder<T> container) where T : ContainerResource
        {
            /// <summary>
            /// Configures the container resource with a persistent lifetime and the <c>forge-aspire</c> Docker Desktop project group
            /// label.
            /// </summary>
            /// <param name="serviceName">The service name assigned to the <c>com.docker.compose.service</c> label.</param>
            /// <returns>The configured <see cref="IResourceBuilder{T}" /> instance.</returns>
            public IResourceBuilder<T> WithForgeContainerDefaults(string serviceName)
            {
                return container
                    .WithContainerRuntimeArgs("--label", DockerComposeProjectLabel, "--label", $"com.docker.compose.service={serviceName}")
                    .WithLifetime(ContainerLifetime.Persistent);
            }
        }

        /// <param name="container">The <see cref="IResourceBuilder{ContainerResource}" /> to configure.</param>
        extension(IResourceBuilder<ContainerResource> container)
        {
            /// <summary>
            /// Configures the Garage object-storage service for Docker Compose publishing with health checks, a restart policy, and
            /// production tokens.
            /// </summary>
            /// <param name="builder">The distributed application builder.</param>
            /// <returns>The configured <see cref="IResourceBuilder{ContainerResource}" /> instance.</returns>
            public IResourceBuilder<ContainerResource> WithGaragePublishConfiguration(IDistributedApplicationBuilder builder)
            {
                if (builder.ExecutionContext.IsPublishMode)
                {
                    var garageRpcSecret = builder.AddParameter("garage-rpc-secret", true);
                    var garageAdminToken = builder.AddParameter("garage-admin-token", true);
                    var garageMetricsToken = builder.AddParameter("garage-metrics-token", true);

                    container.WithEnvironment("GARAGE_RPC_SECRET", garageRpcSecret)
                        .WithEnvironment("GARAGE_ADMIN_TOKEN", garageAdminToken)
                        .WithEnvironment("GARAGE_METRICS_TOKEN", garageMetricsToken);
                }

                return container.PublishAsDockerComposeService((_, service) =>
                {
                    service.Restart = "unless-stopped";

                    service.Healthcheck = new Healthcheck
                    {
                        Test = ["CMD", "/garage", "status"],
                        Interval = "5s",
                        Timeout = "5s",
                        Retries = 10,
                        StartPeriod = "0s"
                    };
                });
            }

            /// <summary>
            /// Configures the Keycloak service for run mode or Docker Compose publishing mode.
            /// </summary>
            /// <param name="builder">The distributed application builder.</param>
            /// <param name="keycloakPublicUrlParameter">
            /// When in publish mode, receives the parameter representing the public Keycloak
            /// URL.
            /// </param>
            /// <param name="verifyEmailParameter">
            /// When in publish mode, receives the parameter controlling email verification and email changes.
            /// </param>
            /// <returns>The configured <see cref="IResourceBuilder{ContainerResource}" /> instance.</returns>
            public IResourceBuilder<ContainerResource> WithKeycloakEnvironmentAndPublishConfiguration(IDistributedApplicationBuilder builder, out IResourceBuilder<ParameterResource> keycloakPublicUrlParameter, out IResourceBuilder<ParameterResource> verifyEmailParameter)
            {
                if (builder.ExecutionContext.IsPublishMode)
                {
                    keycloakPublicUrlParameter = builder.AddParameter("keycloak-public-url");
                    var forgePublicUrlParameter = builder.AddParameter("forge-public-url");
                    verifyEmailParameter = builder.AddParameter("forge-keycloak-verify-email");
                    var smtpHostParameter = builder.AddParameter("forge-smtp-host");
                    var smtpPortParameter = builder.AddParameter("forge-smtp-port");
                    var smtpFromParameter = builder.AddParameter("forge-smtp-from");
                    var smtpFromNameParameter = builder.AddParameter("forge-smtp-from-name");
                    var smtpAuthParameter = builder.AddParameter("forge-smtp-auth");
                    var smtpUserParameter = builder.AddParameter("forge-smtp-user");
                    var smtpPasswordParameter = builder.AddParameter("forge-smtp-password", true);
                    var smtpSslParameter = builder.AddParameter("forge-smtp-ssl");
                    var smtpStartTlsParameter = builder.AddParameter("forge-smtp-starttls");

                    container.WithArgs("start", "--import-realm")
                        .WithEnvironment("KC_HOSTNAME", keycloakPublicUrlParameter)
                        .WithEnvironment("KC_HTTP_ENABLED", "true")
                        .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
                        .WithEnvironment("FORGE_BASE_URL", forgePublicUrlParameter)
                        .WithEnvironment("FORGE_DEV_REDIRECT_URI", $"{forgePublicUrlParameter}/*")
                        .WithEnvironment("FORGE_DEV_WEB_ORIGIN", forgePublicUrlParameter)
                        .WithEnvironment("FORGE_KEYCLOAK_SSL_REQUIRED", "external")
                        .WithEnvironment("FORGE_KEYCLOAK_VERIFY_EMAIL", verifyEmailParameter)
                        .WithEnvironment("FORGE_SMTP_HOST", smtpHostParameter)
                        .WithEnvironment("FORGE_SMTP_PORT", smtpPortParameter)
                        .WithEnvironment("FORGE_SMTP_FROM", smtpFromParameter)
                        .WithEnvironment("FORGE_SMTP_FROM_NAME", smtpFromNameParameter)
                        .WithEnvironment("FORGE_SMTP_AUTH", smtpAuthParameter)
                        .WithEnvironment("FORGE_SMTP_USER", smtpUserParameter)
                        .WithEnvironment("FORGE_SMTP_PASSWORD", smtpPasswordParameter)
                        .WithEnvironment("FORGE_SMTP_SSL", smtpSslParameter)
                        .WithEnvironment("FORGE_SMTP_STARTTLS", smtpStartTlsParameter)
                        .WithEnvironment("FORGE_SPI_BASE_URL", $"http://{AppHostConstants.Forge}:${{FORGE_PORT}}");
                }
                else
                {
                    keycloakPublicUrlParameter = null;
                    verifyEmailParameter = null;

                    container.WithArgs("start-dev", "--import-realm")
                        .WithEnvironment("KC_HOSTNAME", AppHostConstants.DevelopmentKeycloakPublicUrl)
                        .WithEnvironment("FORGE_BASE_URL", DevelopmentForgePublicUrl)
                        .WithEnvironment("FORGE_KEYCLOAK_SSL_REQUIRED", "none")
                        .WithBindMount("../docker/keycloak/themes/forge", "/opt/keycloak/themes/forge", true);
                }

                return container.PublishAsDockerComposeService((_, service) =>
                {
                    service.Build = new Build
                    {
                        Context = "docker/keycloak",
                        Dockerfile = "Dockerfile"
                    };

                    service.Image = null;
                    service.Restart = "unless-stopped";
                    service.Ports = ["127.0.0.1:${KEYCLOAK_PORT:-8081}:8080"];
                    service.DependsOn[AppHostConstants.PostgresAuthentication].Condition = ServiceConditionConstants.ServiceHealthy;

                    service.Healthcheck = new Healthcheck
                    {
                        Test = ["CMD-SHELL", @"exec 3<>/dev/tcp/127.0.0.1/9000 && echo -e 'GET /health/ready HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"],
                        Interval = "10s",
                        Timeout = "5s",
                        Retries = 15,
                        StartPeriod = "0s"
                    };
                });
            }
        }
    }
}
