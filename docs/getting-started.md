# Getting started

How to go from a clean clone of `mycelium-forge` to a running, debuggable instance of Forge on your
own machine. This walks through **JetBrains Rider** as the reference IDE, with a plain `dotnet run`
path alongside it for anyone not using Rider's Dev Containers support. Local services are orchestrated by the
.NET Aspire AppHost (`Mycelium.Forge.AppHost`).

If you just want to see the app running without opening an editor at all, skip to
[Just run it](#just-run-it).

## Prerequisites

- **Podman** (default — via **Podman Desktop** or the Podman CLI) **or Docker Desktop**, running before you do anything else below.
  - **Windows (Podman):** use the **WSL 2** provider (Hyper-V is not required and is unavailable on Windows Home). Make sure WSL is up to date (`wsl --update`) so the Podman machine boots with cgroup v2. To use `podman compose` without Docker Desktop installed, enable the built-in Compose extension in Podman Desktop (**Settings → Resources → Compose → Setup**).
- **JetBrains Rider**, a reasonably current version — Dev Containers support ships bundled; if you
  don't see the options described below, update Rider first.
- Git, obviously, and an SSH agent running locally if you plan to open the project as a Dev Container
  directly from its GitHub URL rather than from an already-cloned folder (see
  [Option A2](#a2-from-the-welcome-screen-no-clone-needed) below).

You do **not** need the .NET SDK installed locally for the Dev Container path — it's already inside
the container. You do need it if you choose [Option B](#option-b-run-the-apphost-on-your-machine)
instead.

## Option A: Dev Container in Rider (Docker)

This gets you a full .NET SDK plus a Docker daemon of its own, so the Aspire AppHost can start PostgreSQL,
Garage (object storage), Keycloak (identity provider), the migrator and seeder, and Forge itself. The
repository lives in a container volume (see [A2](#a2-from-the-welcome-screen-no-clone-needed)).

> **Note:** The Dev Container uses `docker-in-docker` internally and does not include Podman. If you use Podman without Docker Desktop on your host, prefer [Option B](#option-b-run-the-apphost-on-your-machine). Inside the Dev Container, always use the **`Mycelium.Forge.AppHost (Docker)`** launch profile (since the default profile targets Podman).

### A1. From an already-cloned repo (not recommended)

> **Heads up:** this bind-mounts your local folder. On Windows/macOS the files are not owned by the container's
> non-root `forge` user, so builds fail (`MSB3374 ... cannot be set`). Prefer A2 below, which clones into a
> container volume.

1. Clone the repo and open it in Rider as a normal local project.
2. Open the **Services** tool window (bottom toolbar, or <kbd>Alt+8</kbd>).
3. Find **Dev Containers** in the list, right-click it (or use the **+** button) and choose
   **Create Dev Container from local project**.

   (There's also a gutter icon in `devcontainer.json` itself that does the same thing — **Create Dev
   Container and Mount Sources…** — but it only appears once Rider has a working Docker connection
   configured under `Settings/Preferences → Build, Execution, Deployment → Docker`; the Services tool
   window route above works regardless and is easier to find.)
4. Pick **Rider** as the backend IDE when prompted.
5. Watch progress in the **Services** tool window — this is Rider building the workspace image,
   installing the Docker-in-Docker feature, and
   **downloading the Rider backend into the container**. That backend download only happens once and
   can take a while (several hundred MB+) — subsequent connects reuse it and are fast.
6. Once it's ready, click **Connect**. Rider reopens the project from inside the container.

### A2. From the Welcome screen (no clone needed)

This is the supported route: the repo is cloned into a container volume, so the non-root `forge` user owns
every file.

1. On Rider's Welcome screen, click **Remote Development**, then **Create Dev Container**.
2. Rider auto-detects your local Docker connection. If it doesn't, make sure Docker Desktop is
   running.
3. Choose **Rider** as the backend IDE.
4. Under project source, choose **Git Repository** and give it this repo's URL. Let it auto-detect
   `.devcontainer/devcontainer.json`.
5. Click **Build Container and Continue**.
6. Once built, the project opens inside the container automatically.

### Once you're connected

You're now working inside the `workspace` container, with the repository in a container volume at
`/workspaces/mycelium-forge` and the .NET SDK already there. Start the Aspire AppHost from the terminal
using the Docker launch profile (`dotnet run --project Mycelium.Forge.AppHost --launch-profile "Mycelium.Forge.AppHost (Docker)"`): Postgres, Garage, Keycloak, the migrator, the seeder, and Forge
run as containers/processes inside this container.

- **Run/debug the app**: open `Mycelium.Forge.sln`, select the **`Mycelium.Forge.AppHost (Docker)`** launch profile for `Mycelium.Forge.AppHost`,
  and Run or Debug as usual (▶ / 🐞 in the toolbar, or <kbd>Shift+F10</kbd> / <kbd>Shift+F9</kbd>). The
  database, storage and authentication settings are injected by the AppHost, so this just works -
  no local `appsettings.json` to create.
- **Run tests**: use Rider's built-in test runner (right-click a test project or class → **Run
  Unit Tests**), or `dotnet test` from the integrated terminal.
- The Aspire dashboard port is random: use the URL (with its login token) printed by the AppHost; the IDE
  forwards it automatically, as it does Forge (5000) and Keycloak (8081).
- **Getting a shell**: Rider's integrated terminal already opens inside the container — no extra step
  needed. From a plain host terminal instead (Rider not open, or not connected right now), with the
  container already running:
  ```
  docker exec -it -u forge <container-name> bash
  ```

### Claude Code inside the Dev Container

The Dev Container includes the Claude Code CLI and runs as a non-root user (`forge`), so
`claude --dangerously-skip-permissions` is available from the integrated terminal if you want it — the CLI
refuses that flag when launched as root, which is why the container doesn't run as root in the first place.
Login state persists across rebuilds (it lives in a named Docker volume), so you only need to `claude login`
once. Skipping permission prompts is still a real trust decision, not just a root-vs-non-root technicality —
only use it in a container you're comfortable giving broad, prompt-free access to.

## Option B: run the AppHost on your machine (Podman or Docker)

If you'd rather work outside a Dev Container - plain Rider on your host, .NET SDK installed locally -
the Aspire AppHost still gives you Postgres/Garage/Keycloak, the migrator and seeder, and Forge.

`Mycelium.Forge.AppHost/Properties/launchSettings.json` ships two profiles:
- **`Mycelium.Forge.AppHost`** (default): runs with **Podman** (`ASPIRE_CONTAINER_RUNTIME=podman`).
- **`Mycelium.Forge.AppHost (Docker)`**: runs with **Docker** (`ASPIRE_CONTAINER_RUNTIME=docker`).

1. Open `Mycelium.Forge.sln` in Rider normally (no Dev Container) and run or debug the
   `Mycelium.Forge.AppHost` project with the matching profile, or from the repo root:
   ```
   # Podman (default)
   dotnet run --project Mycelium.Forge.AppHost

   # Docker (alternative)
   dotnet run --project Mycelium.Forge.AppHost --launch-profile "Mycelium.Forge.AppHost (Docker)"
   ```
2. Open the Aspire dashboard URL printed in the console (it carries a login token). Wait for the migrator and
   seeder to finish and for `forge` to be running.
3. Browse to **http://localhost:5000**.

Forge runs as a normal host process started by the AppHost, so debugging the AppHost debugs Forge. Always start
Forge through the AppHost: the database, storage and authentication settings are injected by it as environment
variables.

## Just run it

No editor, no interactive development — just see a working Forge instance:

```
# Podman (default)
dotnet run --project Mycelium.Forge.AppHost

# Docker (alternative)
dotnet run --project Mycelium.Forge.AppHost --launch-profile "Mycelium.Forge.AppHost (Docker)"
```

This starts the Aspire AppHost, which brings up Postgres, Garage, Keycloak, the one-shot migrator (`migrate`),
the seeder (`seed dev` in local development), and the app itself, in dependency order (the app doesn't start until `seeder` finishes
successfully). Once it settles, browse to **http://localhost:5000**.

Note that `seeder` runs `seed dev` locally, resetting the database schema and replacing Keycloak users on each AppHost run so local development always starts from clean sample data. In production Docker Compose publishing, `seeder` runs `seed` to apply baseline platform and reference data idempotently.

## Resetting local state

Stop the AppHost (and any persistent containers) first, then remove the named volumes for your runtime:

```
# Podman
podman volume rm forge-postgres-data forge-keycloak-postgres-data forge-garage-meta forge-garage-data

# Docker
docker volume rm forge-postgres-data forge-keycloak-postgres-data forge-garage-meta forge-garage-data
```

This removes Postgres data, Garage's buckets/keys and Keycloak's realm state. The next
AppHost start begins from scratch. Use this if something's in a state you
don't trust, or after pulling changes that touch the database schema.

## Upgrading an existing Keycloak realm (from 0.3.0)

Keycloak starts with `--import-realm`, which skips realms that already exist. On an upgrade from 0.3.0 (where `forge` already exists in Keycloak's database), apply these settings once on the `forge` realm in the Keycloak Admin Console. Step 6 (`forge-sync` runtime sync client) is **required for every upgrade**, regardless of email verification; steps 1–5 are needed before enabling `FORGE_KEYCLOAK_VERIFY_EMAIL=true`:

1. **Event listener**: **Realm settings → Events → Event listeners** → add `forge-email-updated` (keeping `jboss-logging`) → **Save**.
2. **Required actions**: **Authentication → Required actions** → confirm **Verify Email** (`VERIFY_EMAIL`) is enabled and toggle **Update Email** (`UPDATE_EMAIL`) **On** *(unregistered actions appear at the bottom with **Enabled** off; toggling it on registers and enables it in one step)*.
3. **Email verification**: **Realm settings → Login** → enable **Verify email** (to match `FORGE_KEYCLOAK_VERIFY_EMAIL=true`).
4. **SMTP settings**: **Realm settings → Email** → configure **Host**, **Port**, **From**, **From display name**, and authentication/SSL/StartTLS fields to match `FORGE_SMTP_*` → **Save** and **Test connection** *(requires an email address set on the logged-in admin account in the `master` realm)*.
5. **Client Home URL**: **Clients → `forge-web` → Settings → Access settings → Home URL** → set to your `FORGE_PUBLIC_URL` → **Save** *(enables the "Back to Application" link on email verification and email update info screens)*.
6. **Runtime sync client**: **Clients → Create client** → enter Client ID `forge-sync`, in **Capability config** turn **Client authentication** On, tick **Service account roles**, untick **Standard flow** (leave **Direct access grants** unticked), then **Save**. Open **Credentials**, type the value of `FORGE_SYNC_CLIENT_SECRET` into **Client Secret** and **Save**. Then open **Service account roles** → **Assign role** → **Filter by clients** → assign `realm-management` roles `manage-users` and `view-users`. Finally, open **Client scopes** → **Add client scope** → select `kc-admin-api` and add it as **Default**, then open **`forge-sync-dedicated` → Scope** → turn **Full scope allowed** Off → **Assign role** → **Filter by clients** → assign `realm-management` roles `manage-users` and `view-users`.

For local development, removing the `forge-keycloak-postgres-data` volume (see [Resetting local state](#resetting-local-state)) lets Keycloak re-import `docker/keycloak/forge-realm.json` cleanly.

## Troubleshooting

- **"Cannot connect to Podman / Docker daemon"** — your Podman machine (`podman machine start` or Podman Desktop) or Docker Desktop isn't running. Start it and wait for it to fully initialize before retrying.
- **Podman machine fails to start on Windows (WSL 2 / systemd)** — run `wsl --update` in an elevated terminal so WSL 2 runs a kernel with cgroup v2 enabled (required by Podman 6 / Fedora 44).
- **Running both Docker Desktop and Podman on Windows** — start **Docker Desktop first**, then `podman machine start`. Starting Podman first binds `\\.\pipe\docker_engine` and causes Docker Desktop to fail on startup with `Access is denied`. Also stop persistent containers in one runtime before launching the AppHost in the other so fixed host ports don't collide.
- **Port already in use** (5000, 5432, 5433, 8081, 3900, 3903) - something else on your machine is already
  using it. Stop that; these ports are fixed in `Mycelium.Forge.AppHost/Program.cs` and the Forge launch profile.
- **A resource won't go "healthy"** - open it in the Aspire dashboard and read its console logs.
- **Stale/weird state after switching branches** - reset the local state as above, then start the AppHost again.

## What's here, and what isn't yet

- Every credential in `Mycelium.Forge.AppHost/Program.cs` / `docker/garage.toml` is a fixed, checked-in, dev-only
  value. Never reuse any of it anywhere real.
- The database migration that runs is a small **placeholder**, not the real Forge schema — that
  lands once the model-driven schema generator ships. Don't build on it.
- Forge's Keycloak here runs a minimal realm, just enough to exist and be reachable. Account/
  organization sign-up isn't wired up yet.
- There's no PgBouncer, and none is needed for local development — it's a scaling component for
  much larger deployments.

For the reasoning behind these choices, see `docs/design.md` — DD-09 (devcontainer), DD-18
(migrations), DD-20 (identity provider), DD-21 (object storage), DD-23 (PostgreSQL version) and §12.2
(why there's no PgBouncer).
