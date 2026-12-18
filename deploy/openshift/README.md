# Deploying Forge on OpenShift

```
                                                                                   ┌──▶ forge :8080 ──────┬──▶ forge-postgres :5432
browser ──HTTPS──▶ OpenShift router ──TLS passthrough──▶ forge-nginx :8443 ──HTTP──┤   (/ : Blazor, API)  └──▶ garage :3900 (S3)
                   (Route "forge")                       (terminates TLS)          │          ▲ │
                                                                                   └──▶ keycloak :8080 ───────▶ keycloak-postgres :5432
                                                                                       (/auth/ : sign-in)
```

One nginx, one Route and one certificate serve Forge at the root and Keycloak under `/auth/`. The OpenShift router does not decrypt anything: it forwards the encrypted stream to nginx, which holds the certificate and proxies plain HTTP, including the `/_blazor` WebSocket. Forge and Keycloak trust `X-Forwarded-*` headers only from the pod network (`ReverseProxy__KnownNetwork`, `KC_PROXY_TRUSTED_ADDRESSES`). Forge talks to Keycloak directly over the pod network for discovery, tokens and the Admin REST API, and Keycloak calls Forge back for the scope short name validator.

Before the web host starts, the Forge pod runs two init containers from the same image: `migrate` applies the schema (DD-18) and `seed` creates the reference data and the `forge-admin` bootstrap administrator. Both are idempotent and run on every pod start.

| File | Content |
|---|---|
| `kustomization.yaml` | The values you edit: namespace, image tags, public host name, pod network CIDR |
| `forge.yaml` | Forge Deployment (with the `migrate` and `seed` init containers) and Service |
| `imagestream.yaml` | The Forge and Keycloak releases the cluster follows, re-checked on GHCR every 15 minutes |
| `forge-postgres.yaml`, `forge-postgres-init.sh` | Forge's PostgreSQL StatefulSet (10 Gi), Service, and the script creating the `forge_runtime` role on first initialisation |
| `keycloak.yaml` | Keycloak Deployment and Service |
| `keycloak-postgres.yaml` | Keycloak's PostgreSQL StatefulSet (2 Gi) and Service |
| `garage.yaml`, `garage.toml` | Garage object storage StatefulSet (40 Gi), Service and configuration |
| `nginx.yaml`, `nginx.conf` | nginx Deployment, Service and configuration |
| `route.yaml` | The public entry point (TLS passthrough, HTTP redirected to HTTPS) |
| `network-policies.yaml` | Router → nginx → Forge and Keycloak → their stores, nothing else |

The Secrets are created by hand and never committed; see [Secrets](#secrets).

## Prerequisites

- The `oc` CLI, and an account allowed to create resources in an OpenShift project.
- A Forge release that publishes both `ghcr.io/mycelium-cmbse/mycelium-forge` and `ghcr.io/mycelium-cmbse/mycelium-forge-keycloak`, with both packages set to **public** (GitHub → the package → *Package settings*). Earlier releases have no Keycloak image and trust forwarded headers from any address.
- A host name. A name under the cluster's application domain (`<name>.apps.<cluster-domain>`) resolves to the router already; any other name needs a DNS CNAME to the router's canonical host name (`oc get route forge -o jsonpath='{.status.ingress[0].routerCanonicalHostname}'`).
- A certificate and private key for that host name in PEM format, the certificate file containing the full chain (server certificate first, then intermediates).
- The cluster must be able to pull from `ghcr.io` and `docker.io`. If it only pulls through an internal mirror, change the image names in `kustomization.yaml` (`images[].newName`).
- A default StorageClass, or a `storageClassName` added to the volume claim templates.
- A project quota of at least 4 CPUs and 8 Gi of memory in limits, and 64 Gi of storage (`oc describe quota`): the containers' limits add up to 3.25 CPUs and about 7.1 Gi, an nginx rollout briefly runs a second nginx pod, and the volume claims request 52 Gi, leaving 12 Gi to expand them. Forge and Keycloak roll out with the `Recreate` strategy, since a second pod of either would not fit; each is unavailable for its restart.

## Secrets

| Secret | Keys | Read by |
|---|---|---|
| `forge-postgres` | `username`, `password`, `runtime-password` | PostgreSQL (first initialisation), the migrator, the seeder and Forge |
| `keycloak-postgres` | `username`, `password` | Keycloak's PostgreSQL (first initialisation) and Keycloak |
| `keycloak` | `admin-password`, `client-secret`, `sync-client-secret`, `spi-api-key` | Keycloak, the seeder and Forge |
| `garage` | `access-key`, `secret-key`, `rpc-secret`, `admin-token`, `metrics-token` | Garage and Forge |
| `forge` | `bootstrap-admin-password` | The seeder, when it first creates `forge-admin` in Keycloak |
| `forge-tls` | `tls.crt` (full chain), `tls.key` | nginx, at start-up |

Create them in the project, from a folder outside the repository. In Git Bash, run `export MSYS_NO_PATHCONV=1` first.

```bash
oc create secret generic forge-postgres \
  --from-literal=username=forge \
  --from-literal=password="$(openssl rand -hex 24)" \
  --from-literal=runtime-password="$(openssl rand -hex 24)"
oc create secret generic keycloak-postgres \
  --from-literal=username=keycloak \
  --from-literal=password="$(openssl rand -hex 24)"
oc create secret generic keycloak \
  --from-literal=admin-password="$(openssl rand -hex 24)" \
  --from-literal=client-secret="$(openssl rand -hex 32)" \
  --from-literal=sync-client-secret="$(openssl rand -hex 32)" \
  --from-literal=spi-api-key="$(openssl rand -hex 32)"
oc create secret generic garage \
  --from-literal=access-key="GK$(openssl rand -hex 12)" \
  --from-literal=secret-key="$(openssl rand -hex 32)" \
  --from-literal=rpc-secret="$(openssl rand -hex 32)" \
  --from-literal=admin-token="$(openssl rand -hex 24)" \
  --from-literal=metrics-token="$(openssl rand -hex 24)"
oc create secret generic forge --from-literal=bootstrap-admin-password='<initial password of forge-admin>'
oc create secret tls forge-tls --cert=fullchain.pem --key=privkey.pem
```

Both PostgreSQL instances read their Secret only when they initialise an empty volume, and Garage creates its access key only on first start. Once the data exists, rotating one of these values means changing it in the store first, then in the Secret, then restarting its clients.

## First deployment

1. **Log in.** In the web console, open your user menu → *Copy login command*, then run the `oc login --token=… --server=…` it shows.

2. **Select the project.** `oc project mycelium-cmbse-forge`. To deploy into another project, change `namespace:` in `kustomization.yaml`.

3. **Find the pod network.** Run `oc get network.config.openshift.io cluster -o jsonpath='{.status.clusterNetwork[*].cidr}'`. If you are not allowed to, ask the administrators for the *cluster network CIDR*; the OpenShift default is `10.128.0.0/14`.

4. **Edit `kustomization.yaml`.** Set `PUBLIC_HOST` to the host name (no scheme, no port), `POD_NETWORK_CIDR` to the value from step 3, Forge and Keycloak follow the latest stable release; to deploy another, see [Pin or roll back](#day-to-day-operations).

5. **Create the [Secrets](#secrets).**

6. **Preview, then validate against the cluster.**
   ```bash
   oc kustomize deploy/openshift
   oc apply -k deploy/openshift --dry-run=server
   ```

7. **Deploy.** Forge's init containers wait, restarting, until PostgreSQL and Keycloak are ready; the first start takes a few minutes.
   ```bash
   oc apply -k deploy/openshift
   oc rollout status statefulset/forge-postgres
   oc rollout status statefulset/keycloak-postgres
   oc rollout status statefulset/garage
   oc rollout status deployment/keycloak
   oc rollout status deployment/forge
   oc rollout status deployment/forge-nginx
   ```

8. **Verify.**
   ```bash
   curl -sI https://<PUBLIC_HOST>/ | grep -iE "^HTTP|strict-transport-security"
   curl -sI http://<PUBLIC_HOST>/ | grep -iE "^HTTP|location"
   curl -s https://<PUBLIC_HOST>/auth/realms/forge/.well-known/openid-configuration | grep -o '"issuer":"[^"]*"'
   ```
   The first must return `200` and a `Strict-Transport-Security` header; Forge only sends that header when it trusts nginx's `X-Forwarded-Proto: https`, so its presence proves the proxy chain is correct. The second must redirect to `https://`. The third must print `https://<PUBLIC_HOST>/auth/realms/forge`. Then sign in as `forge-admin` with the bootstrap password, and change that password.

## Let's Encrypt certificate with certbot

Follow [Bloom's certbot procedure](https://github.com/mycelium-cmbse/mycelium-bloom/blob/main/deploy/openshift/README.md#lets-encrypt-certificate-with-certbot) with the Forge host name, `deploy/forge-nginx` in place of `deploy/bloom-nginx`, and `forge-tls` in place of `bloom-tls`. nginx serves the challenge from `/tmp/acme` exactly as Bloom's does.

## Day-to-day operations

- **Upgrade Forge.** Automatic: the ImageStreams `forge` and `keycloak` re-check `ghcr.io/mycelium-cmbse/mycelium-forge:latest` and `ghcr.io/mycelium-cmbse/mycelium-forge-keycloak:latest` every 15 minutes (the cluster's import interval), and the Deployments' triggers roll out each new image they find. Only the highest stable release moves `latest`. The two streams import independently, so Forge and Keycloak may run different releases for up to one interval; to upgrade both at once, run `oc import-image forge:latest` and `oc import-image keycloak:latest`. `oc get istag` shows the images currently followed. Forge's init containers migrate the schema before the new version serves. Connected users see Blazor's reconnect prompt and must reload.
- **Pin or roll back.** Set `from.name` of both ImageStreams in `imagestream.yaml` to a release tag, for example `ghcr.io/mycelium-cmbse/mycelium-forge:v0.3.0` and `ghcr.io/mycelium-cmbse/mycelium-forge-keycloak:v0.3.0`, then `oc apply -k deploy/openshift`; the triggers roll Forge and Keycloak to it and automatic upgrades stop until `from.name` is back on `latest`. A rollback does not roll the schema back. `oc rollout undo` does not work here, because the triggers restore the ImageStreams' images.
- **Apply restarts Forge and Keycloak.** The triggers replace the Deployments' `:latest` images with the exact image digests; every `oc apply -k` puts `:latest` back, so both restart, and the triggers may restart them once more.
- **Sessions after a redeployment.** Data Protection keys live in Forge's `/tmp` and are lost when the pod is replaced, so every user signs in again after a Forge rollout.
- **Renew the certificate.**
  ```bash
  oc create secret tls forge-tls --cert=fullchain.pem --key=privkey.pem --dry-run=client -o yaml | oc apply -f -
  oc rollout restart deployment/forge-nginx
  ```
- **Change nginx or Garage configuration.** Edit `nginx.conf` or `garage.toml` and apply; the generated ConfigMap name changes, which rolls the workload automatically.
- **Keycloak administration.** The admin console is public at `https://<PUBLIC_HOST>/auth/admin/`; sign in to the `master` realm as `admin` with the `admin-password` key of the `keycloak` Secret.
- **Logs.** `oc logs deployment/forge`, `oc logs deployment/forge -c migrate`, `oc logs deployment/forge -c seed`, `oc logs deployment/keycloak`, `oc logs deployment/forge-nginx` (add `-f` to follow).
- **Status.** `oc get pods,svc,route,pvc`; `oc describe pod <name>` shows probe failures and scheduling events.
- **Remove everything.** `oc delete -k deploy/openshift` keeps the volume claims; delete them with `oc delete pvc -l app.kubernetes.io/part-of=mycelium-forge`, then delete the Secrets.

## Troubleshooting

| Symptom | Cause |
|---|---|
| Forge or Keycloak pod `ImagePullBackOff`, or `oc describe is forge` (or `keycloak`) shows an import error | The tag in `imagestream.yaml` does not exist on GHCR, or the package is not public |
| Forge pod stuck in `Init:CrashLoopBackOff` on `migrate` | `forge-postgres` not ready, or the `forge-postgres` Secret differs from the one the volume was initialised with |
| Forge pod stuck in `Init:CrashLoopBackOff` on `seed` | Keycloak not ready yet, or the `keycloak` Secret's `admin-password` differs from the one Keycloak bootstrapped with |
| Forge never ready, `/ready` failing | The seed did not complete: check `oc logs deployment/forge -c seed` |
| nginx `CrashLoopBackOff`, log `cannot load certificate` | `forge-tls` missing, or the key does not match the certificate |
| nginx log `host not found in upstream` | The `forge` or `keycloak` Service is missing from the namespace |
| Sign-in loops back to the home page | Keycloak's issuer differs from `https://<PUBLIC_HOST>/auth/realms/forge`: check `PUBLIC_HOST` and step 8 |
| Keycloak `Invalid parameter: redirect_uri` | Keycloak imported the realm before `PUBLIC_HOST` was set; the import only runs on an empty database |
| No `Strict-Transport-Security` header | `POD_NETWORK_CIDR` does not contain nginx's pod IP (`oc get pod -o wide`) |
| Upload fails with `413` | The file exceeds `MaximumUploadFileSizeInMB` (250); nginx allows 256 MB |
| Route `Application is not available` | nginx not ready, or `PUBLIC_HOST` DNS points elsewhere |
| Blazor "Attempting to reconnect" loops | The WebSocket is cut: check the Route's `timeout-tunnel` annotation and nginx logs |

## Limits of this setup

- **One Forge replica.** Interactive components keep a Blazor circuit in the pod's memory, and staged uploads are tracked in memory until published. Scaling Forge requires sticky routing from nginx to individual pods and shared Data Protection keys.
- **Client addresses.** A passthrough Route is plain TCP, so nginx, Forge and Keycloak see the router's address instead of the browser's. Preserving it requires the PROXY protocol on the cluster's ingress controller, a cluster-wide administrator setting.
- **Volume growth.** The `gp3-csi` StorageClass allows expansion: raise a claim with `oc patch pvc data-garage-0 -p '{"spec":{"resources":{"requests":{"storage":"50Gi"}}}}'` within the project's storage quota. Editing `volumeClaimTemplates` alone does not resize an existing claim.
- **Single-node stores.** PostgreSQL and Garage each run as one pod on a `ReadWriteOnce` volume; back up the three volumes with the cluster's storage tooling.
