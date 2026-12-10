// ------------------------------------------------------------------------------------------------
// <copyright file="Program.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge
{
    using Autofac.Extensions.DependencyInjection;

    using BlazorBlueprint.Components;

    using Carter;

    using Microsoft.AspNetCore.Diagnostics.HealthChecks;
    using Microsoft.AspNetCore.HttpOverrides;

    using Mycelium.Forge.Common;
    using Mycelium.Forge.Components;
    using Mycelium.Forge.Data;
    using Mycelium.Forge.Extensions;
    using Mycelium.Forge.Orm;
    using Mycelium.Forge.Services;

    using OpenTelemetry.Resources;
    using OpenTelemetry.Trace;

    using ReactiveUI.Builder;

    using Serilog;
    using Serilog.Formatting.Compact;

    /// <summary>
    /// Provides the entry point for the Mycelium Forge package registry.
    /// </summary>
    /// <remarks>
    /// Forge exposes three surfaces over one backing store, per SSS 5.2.3.1: a public web interface,
    /// the Forge HTTP API, and a first-party client library that wraps that API. This host serves the
    /// first two. The web interface renders as static server-side rendering by default; components
    /// that genuinely require interactivity opt in individually with an explicit render mode.
    /// </remarks>
    /// <remarks>
    /// Declared non-static so that <c>WebApplicationFactory&lt;Program&gt;</c> can use it as the entry
    /// point marker for integration tests; a static class cannot be used as a type argument.
    /// </remarks>
    public class Program
    {
        /// <summary>
        /// The service name reported to the observability pipeline.
        /// </summary>
        private const string ServiceName = "Mycelium.Forge";

        /// <summary>
        /// The tag associated with readiness health checks.
        /// </summary>
        private const string ReadinessTag = "ready";

        /// <summary>
        /// Entry point for the Mycelium Forge package registry application.
        /// </summary>
        /// <param name="args">
        /// The command-line arguments provided when starting the application.
        /// </param>
        /// <returns>
        /// A task resolving to the process exit code.
        /// </returns>
        public static Task<int> Main(string[] args)
        {
            return RunAsync(args);
        }

        /// <summary>
        /// Configures and starts the Mycelium Forge host, or runs a one-shot database migration or seeding command.
        /// </summary>
        /// <param name="args">
        /// The command-line arguments provided when starting the application.
        /// </param>
        /// <param name="configureServices">
        /// Optional callback invoked after default seed service registrations to customize dependencies for testing.
        /// </param>
        /// <returns>
        /// A task resolving to the process exit code.
        /// </returns>
        public static async Task<int> RunAsync(string[] args, Action<IServiceCollection> configureServices = null)
        {
            var commandArgs = args.TakeWhile(argument => !argument.StartsWith('-') && !argument.StartsWith('/') && !argument.Contains('=')).ToArray();

            // DD-18: migrations run as an explicit, one-shot invocation - an init container, a
            // `docker compose` one-shot, or an operator command - never at every replica's startup,
            // since DD-03 makes replicas interchangeable and N of them starting together would race.
            // This is checked before the web host is built at all, rather than as a mode flag threaded
            // through the normal startup pipeline: migrating needs a connection string, not Kestrel,
            // Serilog or the rest of the host.
            if (commandArgs is ["migrate"])
            {
                var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";

                var configuration = new ConfigurationBuilder()
                    .SetBasePath(Directory.GetCurrentDirectory())
                    .AddJsonFile("appsettings.json", true, false)
                    .AddJsonFile($"appsettings.{environment}.json", true, false)
                    .AddEnvironmentVariables()
                    .AddCommandLine(args)
                    .Build();

                var connectionString = configuration.GetDatabaseConnectionString();

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    throw new InvalidOperationException("Database connection settings are not configured in DatabaseConnection or ConnectionStrings:Default.");
                }

                var databaseMigrator = new DatabaseMigrator();
                return databaseMigrator.Migrate(connectionString) ? 0 : 1;
            }

            if (commandArgs is ["seed"])
            {
                return await RunSeedAsync(args, false, configureServices);
            }

            if (commandArgs is ["seed", "dev"])
            {
                return await RunSeedAsync(args, true, configureServices);
            }

            if (commandArgs is ["seed", ..])
            {
                await Console.Error.WriteLineAsync($"Unknown seed command: '{string.Join(' ', args)}'. Expected 'seed' or 'seed dev'.");
                return 1;
            }

            var builder = WebApplication.CreateBuilder(args);

            builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());

            builder.WebHost.ConfigureKestrel(options =>
            {
                var packageLimits = builder.Configuration.GetSection(PackageLimitsOptions.SectionName).Get<PackageLimitsOptions>() ?? new PackageLimitsOptions();
                options.Limits.MaxRequestBodySize = packageLimits.MaximumUploadFileSizeInMb.MegabytesToBytes();
            });

            // SSS-FB-OBS-S1A: every server log line is emitted as a structured JSON record.
            builder.Host.UseSerilog((context, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .Enrich.FromLogContext()
                .WriteTo.Console(new CompactJsonFormatter()));

            // SSS-FB-OBS-D2B: OpenTelemetry traces covering inbound HTTP requests.
            builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(ServiceName))
                .WithTracing(tracing => tracing
                    .AddAspNetCoreInstrumentation()
                    .AddOtlpExporter());

            // Registers ForgeReadinessHealthCheck under the "ready" tag to evaluate IForgeContext.IsInitialized.
            builder.Services.AddHealthChecks()
                .AddCheck<ForgeReadinessHealthCheck>("forge_ready", tags: [ReadinessTag]);

            // The Forge HTTP API (SSS-FG-REG-A5E, D6F, Q7G, M8H) is routed through Carter modules.
            builder.Services.AddCarter();

            // Every component is statically server-rendered. No interactive render mode is
            // registered: InteractiveServer is ruled out by horizontal scaling, and no screen
            // requires a component runtime (docs/design.md DD-02, section 7.4).
            // When using Autofac with Blazor Server, SignalR's default implicit DI parameter binding
            // causes stream parameters to be treated as container dependencies, dropping incoming file
            // chunks. Disabling implicit parameter injection ensures binary streams are read directly.
            builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents()
                .AddHubOptions(options => { options.DisableImplicitFromServicesParameters = true; });

            builder.Services.AddBlazorBlueprintComponents();

            builder.Services.AddOptionsSection<ShortcutCommandsOptions>(builder.Configuration);
            builder.Services.AddOptionsSection<KeycloakSpiOptions>(builder.Configuration);

            RxAppBuilder.CreateReactiveUIBuilder().BuildApp();

            builder.RegisterDatabase();
            builder.RegisterServices();
            builder.RegisterViewModels();

            var app = builder.Build();

            // Without this, a request forwarded from a TLS-terminating reverse proxy looks like plain
            // HTTP to UseHttpsRedirection/UseHsts below and gets redirect-looped. KnownIPNetworks/
            // KnownProxies are cleared because the proxy reaches the container through Docker's NAT,
            // not 127.0.0.1, so the default loopback-only trust wouldn't recognize it.
            var forwardedHeadersOptions = new ForwardedHeadersOptions
            {
                ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
            };

            forwardedHeadersOptions.KnownIPNetworks.Clear();
            forwardedHeadersOptions.KnownProxies.Clear();
            app.UseForwardedHeaders(forwardedHeadersOptions);

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler(PageRoutes.Error, true);
                app.UseHsts();
            }

            app.UseStatusCodePagesWithReExecute(PageRoutes.NotFound, createScopeForStatusCodePages: true);

            // SSS-CC-EXT-FG1: the Forge HTTP API is served over HTTPS.
            app.UseHttpsRedirection();

            app.UseAuthentication();
            app.UseAuthorization();

            app.UseAntiforgery();

            app.MapStaticAssets();

            // Liveness probe. Validates that the web server process is alive. Excludes "ready" so unseeded databases do not cause container restart loops.
            app.MapHealthChecks("/healthz", new HealthCheckOptions
            {
                Predicate = check => !check.Tags.Contains(ReadinessTag)
            });

            // Readiness probe. Checks that ForgeContext is initialized before load balancers route user traffic to the instance.
            app.MapHealthChecks("/ready", new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains(ReadinessTag)
            });

            app.MapCarter();

            app.MapRazorComponents<App>()
                .AddInteractiveServerRenderMode();

            await app.RunAsync();

            return 0;
        }

        /// <summary>
        /// Builds a minimal dependency-injection host and executes baseline (<c>seed</c>) or development (<c>seed dev</c>)
        /// database and Keycloak seeding.
        /// </summary>
        /// <param name="args">The command-line arguments forwarded to the host builder.</param>
        /// <param name="isDevelopmentSeed">
        /// <see langword="true" /> to execute destructive development seeding including sample artifacts;
        /// <see langword="false" /> to execute idempotent baseline seeding.
        /// </param>
        /// <param name="configureServices">
        /// Optional callback invoked after default seed service registrations to customize dependencies for testing.
        /// </param>
        /// <returns>A task resolving to <c>0</c> if seeding succeeded; otherwise <c>1</c>.</returns>
        public static async Task<int> RunSeedAsync(string[] args, bool isDevelopmentSeed, Action<IServiceCollection> configureServices = null)
        {
            var hostBuilder = Host.CreateDefaultBuilder(args)
                .UseEnvironment(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development")
                .UseServiceProviderFactory(new AutofacServiceProviderFactory())
                .ConfigureServices((context, services) =>
                {
                    services.AddSeederServices(context.Configuration, isDevelopmentSeed);
                    configureServices?.Invoke(services);
                });

            using var host = hostBuilder.Build();
            using var scope = host.Services.CreateScope();
            var seeder = scope.ServiceProvider.GetRequiredService<IDatabaseSeeder>();
            var keycloakSeeder = scope.ServiceProvider.GetRequiredService<IKeycloakUserSeeder>();

            var databaseSeeded = isDevelopmentSeed
                ? await seeder.SeedDevAsync()
                : await seeder.SeedAsync();

            if (!databaseSeeded)
            {
                return 1;
            }

            var keycloakSeeded = isDevelopmentSeed
                ? await keycloakSeeder.SeedDevAsync()
                : await keycloakSeeder.SeedAsync();

            return keycloakSeeded ? 0 : 1;
        }
    }
}
