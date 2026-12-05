#!/bin/sh
# Obtains the Let's Encrypt certificate for Forge and Keycloak, then renews it.
#
# certbot runs as an unprivileged user, so its work and log directories are under /tmp. The
# HTTP-01 challenge files are written to a volume that nginx serves on port 80.
set -eu

certbot_run() {
    certbot "$@" \
        --config-dir /etc/letsencrypt \
        --work-dir /tmp/certbot/work \
        --logs-dir /tmp/certbot/logs \
        --non-interactive
}

staging=""

if [ "${LETSENCRYPT_STAGING:-false}" = true ]; then
    staging="--staging"
fi

# What the current certificate was requested for. A new one is requested when this changes: other
# host names, or a move between the staging and the production service.
request="$FORGE_HOSTNAME $KEYCLOAK_HOSTNAME staging=${LETSENCRYPT_STAGING:-false}"
request_file=/etc/letsencrypt/forge-request

if [ ! -s /etc/letsencrypt/live/forge/fullchain.pem ] || [ "$(cat "$request_file" 2> /dev/null)" != "$request" ]; then
    # Let's Encrypt allows five failed validations per host name per hour; retrying every fifteen
    # minutes stays under that while DNS is still being set up.
    until certbot_run certonly --webroot --webroot-path /var/www/certbot \
        --cert-name forge --force-renewal --renew-with-new-domains \
        --domain "$FORGE_HOSTNAME" --domain "$KEYCLOAK_HOSTNAME" \
        --email "$LETSENCRYPT_EMAIL" --agree-tos --no-eff-email $staging; do
        echo "forge certbot: no certificate yet, trying again in 15 minutes"
        sleep 900
    done

    echo "$request" > "$request_file"
fi

while sleep 43200; do
    certbot_run renew --webroot --webroot-path /var/www/certbot || echo "forge certbot: renewal failed, trying again in 12 hours"
done
