// ------------------------------------------------------------------------------------------------
// <copyright file="ComposeFileExtensions.cs" company="Starion Group S.A.">
// 
//   Copyright 2026 Starion Group S.A.
//   SPDX-License-Identifier: Apache-2.0
// 
// </copyright>
// ------------------------------------------------------------------------------------------------

namespace Mycelium.Forge.AppHost.Extensions
{
    using System.Collections.Generic;
    using System.Diagnostics.CodeAnalysis;
    using System.IO;
    using System.Text.RegularExpressions;

    using Aspire.Hosting.Docker.Resources;
    using Aspire.Hosting.Docker.Resources.ComposeNodes;
    using Aspire.Hosting.Docker.Resources.ServiceNodes;

    /// <summary>
    /// Provides extension methods for <see cref="ComposeFile" /> that make the published Docker Compose file usable on its
    /// own: configuration files are embedded in it, and it carries an optional reverse proxy that terminates TLS.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public static partial class ComposeFileExtensions
    {
        /// <summary>
        /// The Compose profile that runs the reverse proxy with a certificate from Let's Encrypt.
        /// </summary>
        private const string LetsEncryptProfile = "letsencrypt";

        /// <summary>
        /// The Compose profile that runs the reverse proxy with a certificate supplied by the operator.
        /// </summary>
        private const string OwnCertificateProfile = "own-certificate";

        /// <summary>
        /// The reverse proxy image. It runs nginx as an unprivileged user and listens on 8080 and 8443.
        /// </summary>
        /// <remarks>
        /// Pinned by digest, like the base images in the Dockerfiles. No tool updates these two constants: when raising a
        /// version, replace the digest with the one the registry reports for the new tag.
        /// </remarks>
        private const string ProxyImage = "nginxinc/nginx-unprivileged:1.30-alpine@sha256:f5116ed4606f3eb015dd4a8e28cb9b351476dc0ad4bc6e9f93b19cec130cdf03";

        /// <summary>
        /// The certbot image that obtains and renews the Let's Encrypt certificate.
        /// </summary>
        private const string CertbotImage = "certbot/certbot:v5.10.0@sha256:c5698da859429ccee0fcc299a8000368198222d1f9e789ab6e388b491e8ce06d";

        /// <summary>
        /// The user and group the reverse proxy and certbot run as; the unprivileged nginx image's own user.
        /// </summary>
        private const string ProxyUser = "101:101";

        /// <summary>
        /// The named volume holding the Let's Encrypt account and certificates.
        /// </summary>
        private const string LetsEncryptVolume = "forge-letsencrypt";

        /// <summary>
        /// The named volume certbot writes HTTP-01 challenge files to and the reverse proxy serves them from.
        /// </summary>
        private const string ChallengeVolume = "forge-acme-challenge";

        /// <summary>
        /// The path where the Let's Encrypt account and certificates are mounted.
        /// </summary>
        private const string LetsEncryptDirectory = "/etc/letsencrypt";

        /// <summary>
        /// The path where the HTTP-01 challenge files are mounted.
        /// </summary>
        private const string ChallengeDirectory = "/var/www/certbot";

        /// <summary>
        /// The network every published service is attached to.
        /// </summary>
        private const string Network = "aspire";

        /// <param name="composeFile">The Docker Compose file model.</param>
        extension(ComposeFile composeFile)
        {
            /// <summary>
            /// Embeds the content of a file in the compose file and mounts it in <paramref name="service" />, so the compose
            /// file does not depend on that file being present next to it.
            /// </summary>
            /// <remarks>
            /// Every <c>$</c> in the file is escaped, because Compose would otherwise read it as one of its own variables. A
            /// <c>@@NAME@@</c> token becomes the Compose variable <c>NAME</c>.
            /// </remarks>
            /// <param name="service">The service that reads the file.</param>
            /// <param name="name">The name of the Compose config.</param>
            /// <param name="path">The absolute path of the file to embed.</param>
            /// <param name="target">The path of the file inside the container.</param>
            public void EmbedFile(Service service, string name, string path, string target)
            {
                var content = File.ReadAllText(path).ReplaceLineEndings("\n").Replace("$", "$$");

                content = ComposeVariableTokenRegex().Replace(content, match =>
                {
                    var variable = match.Groups["name"].Value;

                    return $"${{{variable}:-{variable.ToLowerInvariant().Replace('_', '-')}.invalid}}";
                });

                composeFile.AddConfig(new Config { Name = name, Content = content });
                service.AddConfig(new ConfigReference { Source = name, Target = target });
            }

            /// <summary>
            /// Adds the reverse proxy: nginx terminating TLS in front of Forge and Keycloak, certbot keeping a Let's Encrypt
            /// certificate current, and a one-shot service that hands the two shared volumes to their unprivileged user.
            /// </summary>
            /// <remarks>
            /// The services only start when the <c>letsencrypt</c> or <c>own-certificate</c> Compose profile is active, so an
            /// operator who already runs a reverse proxy on the host is not affected. None of them mounts the container
            /// runtime's socket. Variables used here have a default, because Compose resolves them even when the profile is
            /// inactive. The proxy and certbot keep a writable root file system, because Compose cannot place an embedded file
            /// in a read-only container; apart from the two volumes they only write to their own container's temporary
            /// directory.
            /// </remarks>
            /// <param name="proxyDirectory">The absolute path of the directory holding the proxy configuration and scripts.</param>
            public void AddReverseProxy(string proxyDirectory)
            {
                composeFile.AddVolume(new Volume { Name = LetsEncryptVolume, Driver = "local" });
                composeFile.AddVolume(new Volume { Name = ChallengeVolume, Driver = "local" });

                var volumePermissions = new Service
                {
                    Name = "proxy-volume-permissions",
                    Image = ProxyImage,
                    Profiles = [LetsEncryptProfile, OwnCertificateProfile],
                    User = "0:0",
                    Entrypoint = ["chown", ProxyUser, LetsEncryptDirectory, ChallengeDirectory],
                    NetworkMode = "none",
                    ReadOnly = true,
                    CapDrop = ["ALL"],
                    CapAdd = ["CHOWN"],
                    SecurityOpt = ["no-new-privileges:true"]
                };

                volumePermissions.AddVolume(NamedVolume(LetsEncryptVolume, LetsEncryptDirectory, false));
                volumePermissions.AddVolume(NamedVolume(ChallengeVolume, ChallengeDirectory, false));
                composeFile.AddService(volumePermissions);

                var proxy = new Service
                {
                    Name = "proxy",
                    Image = ProxyImage,
                    Profiles = [LetsEncryptProfile, OwnCertificateProfile],
                    User = ProxyUser,
                    Entrypoint = ["/bin/sh", "/etc/forge/start.sh"],
                    Ports = ["${HTTP_PORT:-80}:8080", "${HTTPS_PORT:-443}:8443"],
                    Networks = [Network],
                    Restart = "unless-stopped",
                    CapDrop = ["ALL"],
                    SecurityOpt = ["no-new-privileges:true"]
                };

                proxy.DependsOn[volumePermissions.Name] = new ServiceDependency { Condition = "service_completed_successfully" };
                proxy.AddVolume(NamedVolume(LetsEncryptVolume, LetsEncryptDirectory, true));
                proxy.AddVolume(NamedVolume(ChallengeVolume, ChallengeDirectory, true));

                proxy.AddVolume(new Volume
                {
                    Name = "certs",
                    Type = "bind",
                    Source = "./certs",
                    Target = "/etc/nginx/certs",
                    ReadOnly = true
                });

                composeFile.EmbedFile(proxy, "proxy-nginx", Path.Combine(proxyDirectory, "nginx.conf"), "/etc/nginx/nginx.conf");
                composeFile.EmbedFile(proxy, "proxy-site-http", Path.Combine(proxyDirectory, "http.conf"), "/etc/forge/http.conf");
                composeFile.EmbedFile(proxy, "proxy-site-https", Path.Combine(proxyDirectory, "https.conf"), "/etc/forge/https.conf");
                composeFile.EmbedFile(proxy, "proxy-start", Path.Combine(proxyDirectory, "start.sh"), "/etc/forge/start.sh");
                composeFile.AddService(proxy);

                var certbot = new Service
                {
                    Name = "certbot",
                    Image = CertbotImage,
                    Profiles = [LetsEncryptProfile],
                    User = ProxyUser,
                    Entrypoint = ["/bin/sh", "/etc/forge/certbot.sh"],
                    Networks = [Network],
                    Restart = "unless-stopped",
                    CapDrop = ["ALL"],
                    SecurityOpt = ["no-new-privileges:true"],
                    Environment = new Dictionary<string, string>
                    {
                        ["FORGE_HOSTNAME"] = "${FORGE_HOSTNAME:-}",
                        ["KEYCLOAK_HOSTNAME"] = "${KEYCLOAK_HOSTNAME:-}",
                        ["LETSENCRYPT_EMAIL"] = "${LETSENCRYPT_EMAIL:-}",
                        ["LETSENCRYPT_STAGING"] = "${LETSENCRYPT_STAGING:-false}"
                    }
                };

                certbot.DependsOn[volumePermissions.Name] = new ServiceDependency { Condition = "service_completed_successfully" };
                certbot.DependsOn[proxy.Name] = new ServiceDependency { Condition = "service_started" };
                certbot.AddVolume(NamedVolume(LetsEncryptVolume, LetsEncryptDirectory, false));
                certbot.AddVolume(NamedVolume(ChallengeVolume, ChallengeDirectory, false));
                composeFile.EmbedFile(certbot, "proxy-certbot", Path.Combine(proxyDirectory, "certbot.sh"), "/etc/forge/certbot.sh");
                composeFile.AddService(certbot);
            }
        }

        /// <summary>
        /// Creates the mount of a named volume in a service.
        /// </summary>
        /// <param name="name">The name of the volume.</param>
        /// <param name="target">The path of the volume inside the container.</param>
        /// <param name="readOnly">A value indicating whether the service may only read the volume.</param>
        /// <returns>The <see cref="Volume" /> describing the mount.</returns>
        private static Volume NamedVolume(string name, string target, bool readOnly)
        {
            return new Volume
            {
                Name = name,
                Type = "volume",
                Source = name,
                Target = target,
                ReadOnly = readOnly
            };
        }

        /// <summary>
        /// Gets the compiled regular expression that matches a <c>@@NAME@@</c> token in an embedded file.
        /// </summary>
        /// <returns>A compiled <see cref="Regex" /> instance.</returns>
        [GeneratedRegex("@@(?<name>[A-Z0-9_]+)@@", RegexOptions.None, 1000)]
        private static partial Regex ComposeVariableTokenRegex();
    }
}
