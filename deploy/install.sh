#!/usr/bin/env bash
# Installs or upgrades Mycelium Forge on a Linux host with Docker.
#
# The script needs no other file from the repository: it downloads the Docker Compose file of a
# release, generates the secrets, and starts Forge with its database, object storage, identity
# provider and an HTTPS reverse proxy.
#
#   mkdir forge && cd forge
#   curl -fsSLO https://github.com/mycelium-cmbse/mycelium-forge/releases/latest/download/install.sh
#   bash install.sh
#
# Running it again in the same directory upgrades to the release the script belongs to; existing
# secrets and answers in .env are kept.
#
# Every question can be answered up front through the environment, for an unattended install:
#
#   FORGE_VERSION        release to install, e.g. v0.3.0 (default: the release this script came with)
#   FORGE_HOSTNAME       host name Forge is served on, e.g. forge.example.com
#   KEYCLOAK_HOSTNAME    host name sign-in is served on, e.g. auth.example.com
#   CERTIFICATE_MODE     letsencrypt (default) or own-certificate
#   LETSENCRYPT_EMAIL    address Let's Encrypt sends expiry notices to (letsencrypt mode)
#   LETSENCRYPT_STAGING  true to use Let's Encrypt's staging service while testing
#   SKIP_VERIFICATION    true to start without verifying the images (not recommended)
#   FORGE_RELEASE_URL    where to download the release files from, for an internal mirror (HTTPS)
#   DOCKER               container command to use (default: docker)

set -euo pipefail

REPOSITORY="mycelium-cmbse/mycelium-forge"
REGISTRY_IMAGE="ghcr.io/${REPOSITORY}"
RELEASE_VERSION="__FORGE_VERSION__"
DOCKER="${DOCKER:-docker}"
MINIMUM_COMPOSE_VERSION="2.23.1"

say() { printf '%s\n' "$*"; }

# Downloads only over HTTPS, redirects included.
download() { curl --proto '=https' --proto-redir '=https' --tlsv1.2 -fsSL "$@"; }
fail() { printf 'install.sh: %s\n' "$*" >&2; exit 1; }

require_command() {
    local name="$1" hint="$2"

    command -v "$name" > /dev/null 2>&1 || fail "'$name' is required but was not found. $hint"
}

# Reads the value of a variable from .env, or prints nothing when it is not there.
env_value() {
    local name="$1"

    [[ -f .env ]] || return 0
    sed -n "s/^${name}=//p" .env | head -n 1
}

# Sets a variable in .env, replacing an earlier value.
set_env() {
    local name="$1" value="$2"

    if [[ -f .env ]] && grep -q "^${name}=" .env; then
        local escaped
        escaped=$(printf '%s' "$value" | sed 's/[&|\\]/\\&/g')
        sed -i "s|^${name}=.*|${name}=${escaped}|" .env
    else
        printf '%s=%s\n' "$name" "$value" >> .env
    fi
}

# Sets a secret in .env only when it has no value yet, so a second run never changes a secret
# that a database or Keycloak has already been initialised with.
ensure_secret() {
    local name="$1" value="$2"

    [[ -n "$(env_value "$name")" ]] || set_env "$name" "$value"
}

# Uses the value from the environment, else from .env, else asks.
answer() {
    local name="$1" question="$2" default="${3:-}" value="${!1:-}"

    [[ -n "$value" ]] || value="$(env_value "$name")"

    if [[ -z "$value" ]]; then
        if [[ -t 0 ]]; then
            if [[ -n "$default" ]]; then
                read -r -p "$question [$default]: " value
                value="${value:-$default}"
            else
                read -r -p "$question: " value
            fi
        else
            value="$default"
        fi
    fi

    [[ -n "$value" ]] || fail "$name is not set. Set it in the environment or run the script in a terminal."
    printf '%s' "$value"
}

version_at_least() {
    local actual="$1" minimum="$2"

    [[ "$(printf '%s\n%s\n' "$minimum" "$actual" | sort -V | head -n 1)" == "$minimum" ]]
}

# ---------- Prerequisites ----------

require_command curl "Install it with your package manager."
require_command openssl "Install it with your package manager."
require_command "$DOCKER" "See https://docs.docker.com/engine/install/ to install Docker Engine."

compose_version=$("$DOCKER" compose version --short 2> /dev/null | sed 's/^v//') \
    || fail "'$DOCKER compose' is not available. Install the Docker Compose plugin."

version_at_least "$compose_version" "$MINIMUM_COMPOSE_VERSION" \
    || fail "Docker Compose $MINIMUM_COMPOSE_VERSION or later is required; found $compose_version."

# ---------- Which release ----------

version="${FORGE_VERSION:-}"

if [[ -z "$version" ]] && [[ "$RELEASE_VERSION" != "__FORGE_""VERSION__" ]]; then
    version="$RELEASE_VERSION"
fi

if [[ -z "$version" ]]; then
    latest=$(download -I -o /dev/null -w '%{url_effective}' "https://github.com/${REPOSITORY}/releases/latest")         || fail "Could not look up the latest release on GitHub. Set FORGE_VERSION, e.g. FORGE_VERSION=v0.3.0."
    version="${latest##*/}"
fi

case "$version" in
    v[0-9]*) ;;
    *) fail "Could not determine the release to install. Set FORGE_VERSION, e.g. FORGE_VERSION=v0.3.0." ;;
esac

say "Installing Mycelium Forge $version in $(pwd)"

# ---------- Answers ----------

forge_hostname=$(answer FORGE_HOSTNAME "Host name for Forge (e.g. forge.example.com)")
keycloak_hostname=$(answer KEYCLOAK_HOSTNAME "Host name for sign-in" "auth.${forge_hostname#*.}")

[[ "$forge_hostname" != "$keycloak_hostname" ]] || fail "Forge and sign-in need two different host names."

certificate_mode="${CERTIFICATE_MODE:-$(env_value COMPOSE_PROFILES)}"

if [[ -z "$certificate_mode" ]]; then
    if [[ -t 0 ]]; then
        say ""
        say "TLS certificate:"
        say "  1) letsencrypt      obtain and renew a free certificate automatically"
        say "  2) own-certificate  use certificate files you provide"
        read -r -p "Choose 1 or 2 [1]: " choice

        case "${choice:-1}" in
            1) certificate_mode=letsencrypt ;;
            2) certificate_mode=own-certificate ;;
            *) fail "Choose 1 or 2." ;;
        esac
    else
        certificate_mode=letsencrypt
    fi
fi

mkdir -p certs

case "$certificate_mode" in
    letsencrypt)
        letsencrypt_email=$(answer LETSENCRYPT_EMAIL "Email address for Let's Encrypt expiry notices")
        say "By continuing you agree to the Let's Encrypt Subscriber Agreement: https://letsencrypt.org/repository/"
        ;;
    own-certificate)
        if [[ ! -s certs/fullchain.pem ]] || [[ ! -s certs/privkey.pem ]]; then
            fail "Put your certificate chain in $(pwd)/certs/fullchain.pem and its key in $(pwd)/certs/privkey.pem, valid for $forge_hostname and $keycloak_hostname, then run this script again."
        fi

        # The proxy runs as user 101 and has to read the key. The mode is only tightened when the
        # key could be handed to that user; otherwise it would lock the proxy out.
        if chown 101 certs/privkey.pem 2> /dev/null; then
            chmod 600 certs/privkey.pem
        else
            say "Note: could not change the owner of certs/privkey.pem; make sure user 101 can read it"
            say "(for example: sudo chown 101 certs/privkey.pem && sudo chmod 600 certs/privkey.pem)."
        fi
        ;;
    *)
        fail "CERTIFICATE_MODE must be letsencrypt or own-certificate."
        ;;
esac

# ---------- Compose file ----------

release_url="${FORGE_RELEASE_URL:-https://github.com/${REPOSITORY}/releases/download/${version}}"

say "Downloading docker-compose.yaml of $version"
download -o docker-compose.yaml.download "${release_url}/docker-compose.yaml"     || fail "Could not download ${release_url}/docker-compose.yaml."
download -o checksums.txt.download "${release_url}/checksums.txt"     || fail "Could not download ${release_url}/checksums.txt."

expected=$(sed -n 's/^\([0-9a-f]\{64\}\) [ *]docker-compose\.yaml$/\1/p' checksums.txt.download)
actual=$(sha256sum docker-compose.yaml.download | cut -d ' ' -f 1)

if [[ -z "$expected" ]] || [[ "$expected" != "$actual" ]]; then
    rm -f docker-compose.yaml.download checksums.txt.download
    fail "docker-compose.yaml does not match the checksum published with $version."
fi

mv docker-compose.yaml.download docker-compose.yaml
mv checksums.txt.download checksums.txt

# ---------- .env ----------

touch .env
chmod 600 .env

set_env TAG "$version"
set_env COMPOSE_PROFILES "$certificate_mode"
set_env FORGE_HOSTNAME "$forge_hostname"
set_env KEYCLOAK_HOSTNAME "$keycloak_hostname"
set_env FORGE_PUBLIC_URL "https://${forge_hostname}"
set_env KEYCLOAK_PUBLIC_URL "https://${keycloak_hostname}"

if [[ "$certificate_mode" == letsencrypt ]]; then
    set_env LETSENCRYPT_EMAIL "$letsencrypt_email"
    set_env LETSENCRYPT_STAGING "${LETSENCRYPT_STAGING:-false}"
fi

ensure_secret POSTGRES_PASSWORD "$(openssl rand -hex 24)"
ensure_secret FORGE_RUNTIME_PASSWORD "$(openssl rand -hex 24)"
ensure_secret KEYCLOAK_DB_PASSWORD "$(openssl rand -hex 24)"
ensure_secret KEYCLOAK_ADMIN_PASSWORD "$(openssl rand -hex 16)"
ensure_secret FORGE_CLIENT_SECRET "$(openssl rand -hex 32)"
ensure_secret KEYCLOAK_SPI_API_KEY "$(openssl rand -hex 32)"
ensure_secret ARTIFACT_STORE_ACCESS_KEY "GK$(openssl rand -hex 12)"
ensure_secret ARTIFACT_STORE_SECRET_KEY "$(openssl rand -hex 32)"
ensure_secret GARAGE_RPC_SECRET "$(openssl rand -hex 32)"
ensure_secret GARAGE_ADMIN_TOKEN "$(openssl rand -hex 24)"
ensure_secret GARAGE_METRICS_TOKEN "$(openssl rand -hex 24)"

# ---------- Verify the images ----------

forge_image="$(env_value IMAGE)"
forge_image="${forge_image:-$REGISTRY_IMAGE}:${version}"
keycloak_image="$(env_value KEYCLOAK_IMAGE)"
keycloak_image="${keycloak_image:-${REGISTRY_IMAGE}-keycloak}:${version}"

verify_images() {
    local image

    if command -v cosign > /dev/null 2>&1; then
        for image in "$forge_image" "$keycloak_image"; do
            cosign verify "$image" \
                --certificate-oidc-issuer https://token.actions.githubusercontent.com \
                --certificate-identity-regexp "^https://github.com/${REPOSITORY}/\.github/workflows/container-image\.yml@refs/tags/v" \
                > /dev/null || fail "The signature of $image could not be verified."
            say "Verified the signature of $image"
        done
    elif command -v gh > /dev/null 2>&1 && gh auth status > /dev/null 2>&1; then
        for image in "$forge_image" "$keycloak_image"; do
            gh attestation verify "oci://${image}" --repo "$REPOSITORY" > /dev/null \
                || fail "The build provenance of $image could not be verified."
            say "Verified the build provenance of $image"
        done
    else
        say ""
        say "Warning: the images were not verified, because cosign is not installed and gh is not"
        say "installed or not signed in."
        say "Install cosign (https://docs.sigstore.dev/cosign/system_config/installation/) and run"
        say "this script again to check that the images were built by ${REPOSITORY}."
        say ""
    fi
}

if [[ "${SKIP_VERIFICATION:-false}" == true ]]; then
    say "Skipping image verification (SKIP_VERIFICATION=true)."
else
    verify_images
fi

# ---------- Start ----------

say "Pulling images"
"$DOCKER" compose pull --quiet

say "Starting Forge"
"$DOCKER" compose up --detach --remove-orphans

say ""
say "Mycelium Forge $version is starting."
say ""
say "  Forge:             https://${forge_hostname}"
say "  Sign-in (admin):   https://${keycloak_hostname}"
say "  Admin user:        admin"
say "  Admin password:    $(env_value KEYCLOAK_ADMIN_PASSWORD)"
say ""

if [[ "$certificate_mode" == letsencrypt ]]; then
    say "The certificate is requested now; both host names must already point at this machine"
    say "and ports 80 and 443 must be reachable. Follow it with:"
    say "  $DOCKER compose logs --follow certbot proxy"
    say ""
fi

say "All secrets are in $(pwd)/.env. Keep that file safe and include it in your backups."
