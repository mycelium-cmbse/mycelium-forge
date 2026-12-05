#!/bin/sh
# Starts nginx for the Forge reverse proxy.
#
# nginx cannot load a TLS site before its certificate exists, and Let's Encrypt cannot issue one
# before nginx answers on port 80. So this script starts with the plain HTTP site when there is no
# certificate yet, switches to the TLS site as soon as one appears, and afterwards reloads nginx
# every hour so renewed or replaced certificates are picked up.
set -eu

operator_certificate=/etc/nginx/certs
letsencrypt_certificate=/etc/letsencrypt/live/forge

mkdir -p /tmp/forge

# Upstream names are resolved per request, which needs the container runtime's DNS server.
nameserver=$(sed -n 's/^nameserver[[:space:]]*//p' /etc/resolv.conf | head -n 1)

case "$nameserver" in
    *:*) nameserver="[$nameserver]" ;;
    *) ;;
esac

echo "resolver $nameserver valid=10s;" > /tmp/forge/00-resolver.conf

select_site() {
    if [ -s "$operator_certificate/fullchain.pem" ] && [ -s "$operator_certificate/privkey.pem" ]; then
        ln -sfn "$operator_certificate" /tmp/forge-tls
    elif [ -s "$letsencrypt_certificate/fullchain.pem" ] && [ -s "$letsencrypt_certificate/privkey.pem" ]; then
        ln -sfn "$letsencrypt_certificate" /tmp/forge-tls
    else
        cp /etc/forge/http.conf /tmp/forge/site.conf
        echo http
        return
    fi

    cp /etc/forge/https.conf /tmp/forge/site.conf
    echo https
}

site=$(select_site)
echo "forge proxy: starting with the $site site"

(
    if [ "$site" = http ]; then
        while [ "$site" = http ]; do
            sleep 15
            site=$(select_site)
        done

        echo "forge proxy: certificate found, switching to the https site"
        nginx -s reload || echo "forge proxy: reload failed"
    fi

    # A failed reload leaves nginx on its previous configuration; keep trying.
    while sleep 3600; do
        nginx -s reload || echo "forge proxy: reload failed"
    done
) &

exec nginx -g 'daemon off;'
