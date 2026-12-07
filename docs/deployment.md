# Deploying Mycelium Forge

This page is for running Forge on your own server. You do not need the source code: every
release carries the files to install it. For a development environment, see
[Getting started](getting-started.md).

## What gets installed

One Docker Compose project with these services:

| Service | What it is |
|---|---|
| `forge` | The Forge web application |
| `migrator` | Applies the database schema, then exits |
| `postgres` | Forge's database |
| `keycloak` | Sign-in and user accounts, with Forge's realm, theme and username check built in |
| `postgres-authentication` | Keycloak's database |
| `garage` | S3-compatible storage for uploaded artifacts |
| `proxy` | nginx, terminating HTTPS in front of Forge and Keycloak |
| `certbot` | Obtains and renews a Let's Encrypt certificate (optional) |

The proxy and certbot run as an unprivileged user and do not have access to the Docker socket.

## What you need

- A Linux server with [Docker Engine](https://docs.docker.com/engine/install/) and Docker Compose
  2.23.1 or later. 4 CPUs and 8 GB of memory is a sensible minimum.
- Two host names that point at the server, one for Forge and one for sign-in, for example
  `forge.example.com` and `auth.example.com`.
- Ports 80 and 443 reachable from the internet. Nothing else needs to be open.

## Install

```bash
mkdir forge && cd forge
curl -fsSLO https://github.com/mycelium-cmbse/mycelium-forge/releases/latest/download/install.sh
bash install.sh
```

Read the script before you run it; it is short. It asks for the two host names and how you want
to handle the TLS certificate, and then:

1. downloads `docker-compose.yaml` of the same release and checks it against the published checksum;
2. generates every secret into `.env`, readable only by you;
3. verifies the images, when `cosign` or `gh` is installed;
4. starts the stack and prints the addresses and the Keycloak administrator password.

### Certificate

- **Let's Encrypt** (default): the certificate is requested when the stack starts and renewed
  automatically. Both host names must already point at the server.
- **Your own certificate**: before running the script, put the certificate chain in
  `certs/fullchain.pem` and its key in `certs/privkey.pem`. The certificate must be valid for both
  host names, and the key must be readable by user 101.

### Unattended install

Every question can be answered through the environment:

```bash
FORGE_HOSTNAME=forge.example.com \
KEYCLOAK_HOSTNAME=auth.example.com \
CERTIFICATE_MODE=letsencrypt \
LETSENCRYPT_EMAIL=ops@example.com \
bash install.sh
```

The comment at the top of `install.sh` lists all variables.

## Upgrade

Download the `install.sh` of the new release into the same directory and run it again. It keeps
every secret in `.env` and reuses your earlier answers; only the release tag changes, unless you
pass new host names or a new certificate mode through the environment. The services that changed
are restarted, and the migrator applies new database migrations before Forge starts.

## Verify what you run

Each release image is signed and carries signed build provenance and a signed SBOM. The digests
are listed in the release notes.

```bash
gh attestation verify oci://ghcr.io/mycelium-cmbse/mycelium-forge:<tag> --owner mycelium-cmbse

cosign verify ghcr.io/mycelium-cmbse/mycelium-forge:<tag> \
  --certificate-oidc-issuer https://token.actions.githubusercontent.com \
  --certificate-identity-regexp '^https://github.com/mycelium-cmbse/mycelium-forge/\.github/workflows/container-image\.yml@refs/tags/v'
```

The same commands work for `ghcr.io/mycelium-cmbse/mycelium-forge-keycloak`. The install files can
be checked with `gh attestation verify install.sh --owner mycelium-cmbse`.

## Back up

All state is in `.env` and in the named volumes of the Compose project:

| Volume | Holds |
|---|---|
| `forge-postgres-data` | Forge's database |
| `forge-keycloak-postgres-data` | Users and sign-in configuration |
| `forge-garage-meta`, `forge-garage-data` | Uploaded artifacts |
| `forge-data-protection-keys` | Keys that keep users signed in across restarts |
| `forge-letsencrypt` | The Let's Encrypt account and certificate |

## Using your own reverse proxy

If the server already has a reverse proxy, leave `COMPOSE_PROFILES` out of `.env`. The `proxy` and
`certbot` services then do not start, and Forge and Keycloak listen on `127.0.0.1:8080` and
`127.0.0.1:8081` (`APP_PORT` and `KEYCLOAK_PORT`). Your proxy must forward the `X-Forwarded-*`
headers. [.env.prod.example](../.env.prod.example) lists the variables to set by hand.

## Known limitation

A new installation starts with an empty database. Forge needs an initial Forge record and
administrator before it is usable, and creating those outside the development sample data is not
implemented yet.
