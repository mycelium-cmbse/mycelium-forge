# AGENTS.md

Guidance for AI coding agents working in this repository.

## Project Overview

Mycelium Forge is the package registry of the Mycelium ecosystem for MBSE artefacts (SysML v2 / KerML `.kpar`, ECSS-E-TM-10-25 Annex C.3, and Capella). It is a .NET 10 (C# 14) single-deployable web application (`Mycelium.Forge`) hosting both the Blazor web interface and the Carter HTTP API (`/api/v1`) over PostgreSQL 18 (raw Npgsql + generated DAOs + DbUp migrations), S3-compatible object storage (Garage / `AWSSDK.S3`), Keycloak (OIDC), a transactional outbox (`Mycelium.Forge.Outbox`), and first-party libraries (`Mycelium.Forge.Common`, `Mycelium.Forge.Client`, `Mycelium.Forge.Serializer.Json`). The UI renders BlazorBlueprint components styled by `Mycelium.Design.Forge` and follows **MVVM with ReactiveUI**.

## Build, Run & Test

```bash
# Restore and build (0 warnings in CI)
dotnet restore Mycelium.Forge.sln
dotnet build Mycelium.Forge.sln --no-restore --no-incremental -p:ContinuousIntegrationBuild=true

# Build offline / skip standalone Tailwind CLI download & compile
dotnet build Mycelium.Forge.sln -p:UseTailwind=false

# Targeted tests (focused verification gate)
dotnet test Mycelium.Forge.Tests/Mycelium.Forge.Tests.csproj --filter "FullyQualifiedName~PublishViewModelTestFixture"

# CI-equivalent .NET test & coverage run (excludes EndToEnd and IgnoreOnCI)
dotnet-coverage collect 'dotnet test Mycelium.Forge.sln --no-restore --no-build --filter "TestCategory!=EndToEnd&TestCategory!=IgnoreOnCI"' -f xml -o coverage.xml

# JavaScript interop tests (also runnable from NUnit via ForgeInteropTestFixture)
node --test --experimental-test-coverage --test-coverage-include=Mycelium.Forge/wwwroot/js/forgeInterop.js --test-reporter=spec --test-reporter-destination=stdout --test-reporter=lcov --test-reporter-destination=lcov.info "Mycelium.Forge.Tests.JavaScript/**/*.test.mjs"
node Mycelium.Forge.Tests.JavaScript/Converters/lcovToSonarConverter.mjs lcov.info sonar-js-coverage.xml
```

### Running locally, migrating & seeding

```bash
# Full local stack via Aspire AppHost (Podman default; add --launch-profile "Mycelium.Forge.AppHost (Docker)" for Docker)
dotnet run --project Mycelium.Forge.AppHost

# One-shot database migrations (DbUp)
dotnet run --project Mycelium.Forge/Mycelium.Forge.csproj -- migrate

# Idempotent baseline seed (root Forge, bootstrap admin, Country, PackageType)
dotnet run --project Mycelium.Forge/Mycelium.Forge.csproj -- seed

# Destructive dev seed (resets schema, runs migrations, uploads sample kpar, seeds dev entities & Keycloak users)
dotnet run --project Mycelium.Forge/Mycelium.Forge.csproj -- seed dev
```

### Code generation (regeneration)

```bash
# Run all regeneration tests (or filter a single target, e.g. AutoGenDtoRegenerationTests)
dotnet test Mycelium.Forge.Generator.Tests/Mycelium.Forge.Generator.Tests.csproj --filter "FullyQualifiedName~RegenerationTests"
```

Generated output is staged under `Mycelium.Forge.Generator.Tests/bin/Debug/net10.0/_Forge.*/`; review and copy into the matching committed `AutoGen*` folders, then verify `ExpectedOutputTestFixture` and the build are green.

## Mandatory reading

- **`DEVELOPMENT_STANDARDS.md`** (repo root) governs org-wide C# conventions across the solution. Read it before authoring code in a session where you have not already done so.
- **`MVVM.md`** (repo root) is the binding specification for ViewModels, lightweight ReactiveUI usage, Blazor components, dialogs, render modes, lifetimes, and layer validation boundaries. Read it before touching `Mycelium.Forge/ViewModels/` or `Mycelium.Forge/Components/`.
- **`TESTING.md`** (repo root) is the binding specification for every fixture (NUnit, Moq, ViewModel, bUnit, codegen, integration, E2E, and JavaScript). Read it in full before touching any `*.Tests/` project.
- **`docs/design.md`** records durable architecture decisions (`DD-01`…`DD-23`), domain invariants (§8.1), render-mode criteria (§7), and the three mirroring seams (§19.1).
- **`docs/roles-permissions-and-behaviors.md`** specifies system roles, permissions, entity/property rules, and declarative behaviors (`ScopeItem`, `ParentDelegation`, `OrganizationScope`, `InvitationWorkflow`).

**Precedence:** `.editorconfig` / `.sln.DotSettings` / analyzer configuration beats prose. This file beats `DEVELOPMENT_STANDARDS.md` where they overlap (see "Project-specific overrides"). `MVVM.md` is authoritative for UI/MVVM; `TESTING.md` is authoritative for fixtures.

## Requirements before the Figma

- Behaviour follows the SSS, `docs/design.md`, and `docs/roles-permissions-and-behaviors.md`, then the OMG KerML / SysML v2 specifications.
- The Figma governs look only. Where Figma and requirements disagree, requirements win.
- **Product boundary (`docs/design.md` §2.2):** Forge is a package registry, never a modelling environment (no model editor, diagram editor, or concurrent-design session handling).

## Architecture

### Solution layout

| Project | Purpose |
|---|---|
| `Mycelium.Forge` | Single deployable: Blazor web UI (`Components/`, `ViewModels/`), Carter HTTP API (`Api/`), app services (`Services/`), seeding (`Data/`), host entry point |
| `Mycelium.Forge.Common` | Shared DTOs (`AutoGenDto/`), enums (`AutoGenEnum/`), comparers, RBAC enums/maps (`AutoGenAuthorization/`), `PermissionGuard` |
| `Mycelium.Forge.Client` | First-party HTTP client library (`IForgeClient`) returning `ErrorOr` |
| `Mycelium.Forge.Dal` | Domain services (`AutoGeneratedServices/` + hand-written `Services/Partials/`), permission services (`AutoGenPermissionService/`), FluentValidation DTO validators (`AutoGenDtoValidator/`) |
| `Mycelium.Forge.Orm` | Raw Npgsql DAOs (`AutoGeneratedDao/`), SQL read filters (`AutoGeneratedFilters/`), DbUp migrations (`Migrations/`), outbox DAO |
| `Mycelium.Forge.Outbox` | Transactional outbox dispatcher hosted service and retry/error classification |
| `Mycelium.Forge.Storage` | Content-addressed object store (`IArtifactStore`, `AWSSDK.S3` / Garage) |
| `Mycelium.Forge.Extractors` | Format manifest extractors (`IArtifactManifestExtractor`: Kpar, ECSS C.3, Capella) |
| `Mycelium.Forge.Serializer.Json` | Model-generated `System.Text.Json` serializers and deserializers |
| `Mycelium.Forge.Generator` | `uml4net` + Handlebars code generator from `Mycelium.Model.Forge` / `Mycelium.Model.CommonPrimitives` and RBAC CSV/JSON resources |
| `Mycelium.Forge.AppHost` | .NET Aspire local orchestrator (PostgreSQL 18, Garage, Keycloak, `migrator`, `seeder`, `forge`) |
| `*.Tests`, `Mycelium.Forge.Tests.JavaScript`, `Mycelium.Forge.EndToEndTests` | Unit/bUnit, contract, codegen, Testcontainers integration, `node:test`, and Playwright suites |

### Web & API layers (`Mycelium.Forge/`)

| Folder | Holds | Never holds |
|---|---|---|
| `Components/` (`.razor` + `.razor.cs` + `.razor.css`) | markup, bindings, first-level form/input validation (`ValidationManager`), navigation, focus, dialogs (`DialogService`), JS interop (`IJsInterop`), view-only UI state & display helpers | DAL/ORM calls, persistence logic |
| `ViewModels/` | screen state, `async Task` / `void` operations, reactive properties & collections (`SourceList<T>`), permission flags, server-assisted pre-validation, notifications via `INotificationService`, row ViewModels (`Rows/`) | `NavigationManager`, `IJSRuntime`, `DialogService`, raw markup |
| `Api/` | Carter `ICarterModule` endpoints (`/api/v1`), request binding, RFC 9457 error mapping (`ErrorExtensions`) | persistence SQL, domain business rules |
| `Services/` | application coordinators (publishing, archive preview, user context, Keycloak sync, staging, notifications) behind interfaces | Razor/Blazor components |
| `Models/` | UI-only presentation / dialog-result models | copies of generated DTOs or enums |
| `Extensions/` | one `<Type>Extensions` class per extended type, C# 14 `extension(...)` blocks | catch-all `*Helper` classes |

### Validation separation across layers

Validation is split cleanly across three layers (full rules in **`MVVM.md`** §5):

1. **Component / Dialog (entry boundary):** First-level input shape and confirmation checks (`ValidationManager` / `InputPromptDialog.ValidateAsync`) for immediate inline feedback; never throws argument exceptions.
2. **ViewModel:** Trusts validated component inputs (never throws argument exceptions) and performs server-assisted pre-checks when inline UI feedback requires DB/context lookups.
3. **Domain / DAL (`ServiceBase<T>`) & API:** Authoritative domain validation (`IDtoValidator<T>`), authorization (`IPermissionService<T>`), transactional hooks, and public-API guards.

### Code generation & generated code is read-only

Files under any `AutoGen*` or `AutoGenerated*` folder (DTOs, enums, comparers, authorization maps, serializers/deserializers, validators, permission services, DAL services, DAOs, read filters) carry `THIS IS AN AUTOMATICALLY GENERATED FILE` / `// <auto-generated />` and **must never be edited directly**.

- **Inputs (read-only NuGet packages):** `Mycelium.Model.Forge` and `Mycelium.Model.CommonPrimitives` (XMI), plus `Mycelium.Forge.Generator/Resources/forge-*.{csv,json}` for RBAC and entity behaviors.
- **Hand-written extensions** live in `partial` classes outside generated folders (e.g., `Mycelium.Forge.Dal/Services/Partials/`).
- **To change generated output:** modify the Handlebars template (`Mycelium.Forge.Generator/Templates/Uml/*.hbs`), helper, or RBAC resource, regenerate via `Mycelium.Forge.Generator.Tests`, copy the staged files, and update reviewed goldens (`Expected/`) deliberately.

### Authorization, seams & errors

- **Dual-layer RBAC:** Every entity operation enforces `IPermissionService<T>` at the DAL service layer and row-level SQL predicates (`AutoGeneratedFilters/`) on reads. Never filter unauthorized records only in memory after querying.
- **Three mirroring seams (`docs/design.md` §19.1):** Preserve `Scope.Origin`, content-addressed resolution behind `IArtifactStore`, and write-authority checks on every write path so Phase 4 mirroring stays additive.
- **Errors (`ErrorOr`):** Services, DAOs, extractors, and client methods return `ErrorOr<T>` (or `ErrorOr<Success>`). Expected failures are `Error` values, never exceptions. Carter endpoints map `ErrorOr` failures to RFC 9457 `ProblemDetails`.
- **Configuration:** Options classes implement `IOptionsSection` (`static abstract string SectionName`), registered with `AddOptionsSection<T>(configuration)`. Defaults live in `appsettings.json`; secrets come from environment variables only.

## MVVM and ReactiveUI (MANDATORY)

See **`MVVM.md`** for the complete specification, lifetimes, dialogs, validation layers, anti-patterns, and reference implementations. Core rules at a glance:

- **Lightweight ReactiveUI:** Use `DisposableViewModel`, `ViewModelComponent<TViewModel>`, `DisposableComponent`, C# 14 `field` `RaiseAndSetIfChanged`, DynamicData `SourceList<T>`, `WhenAnyValue`, and `ObservableExtensions.SubscribeAsync` (`.Switch()` only to cancel superseded in-flight async work). Do **not** use `ReactiveCommand`, `ReactiveUI.Blazor`, or `ObservableAsPropertyHelper<T>` (`ToProperty`).
- **Boundaries:** ViewModels expose `async Task` / `Task<ErrorOr<...>>` / `void` methods, notify outcomes via `INotificationService` (UI-agnostic, allowed), and never inject `NavigationManager`, `IJSRuntime`, or `DialogService`. Components use code-behind only (`.razor.cs`, never `@code {}`), Static SSR by default (explicit `@rendermode InteractiveServer` opt-in), and `EventCallback<T> OnResult` dialogs.
- **Lifetimes & disposal:** Page/component ViewModels are **Transient**; owning components inherit `ViewModelComponent<TViewModel>` (auto-disposing `IDisposable` ViewModels on unmount after subscriptions), and parent `DisposableViewModel`s register owned child `IDisposable` ViewModels in `this.Disposables`. Circuit-wide services are **Scoped**; app-wide services are **Singleton**.

## C# first, JavaScript last

- Write behaviour in C# and Blazor. Use JavaScript only where the browser leaves no choice (focus / `Ctrl+K` shortcut, clipboard, theme `localStorage`, scrolling, large-file upload outside the SignalR circuit).
- Browser interop lives in `Mycelium.Forge/wwwroot/js/forgeInterop.js`, called only through `IJsInterop` from components — never from ViewModels or domain services.
- Configure behaviour from C# via arguments or `data-*` attributes (`data-shortcut-key`), never hard-coded in JS.
- Every JS function has JSDoc and test coverage in `Mycelium.Forge.Tests.JavaScript/Interop/forgeInteropTestFixture.test.mjs`, runnable directly via `node --test` and from NUnit via `Mycelium.Forge.Tests.JavaScript/Interop/ForgeInteropTestFixture.cs`.

## Components and styling

- Build UI from **BlazorBlueprint `Bb*` components** (`BbButton`, `BbDialog`, `BbStepper`, `BbSelect`, `BbInput`, `BbBadge`, etc.) and existing Forge wrappers under `Components/Common/`. Do not duplicate a Blueprint component.
- **Design tokens come from `Mycelium.Design.Forge`**, copied into `Mycelium.Forge/Styles/Generated/` before `BuildTailwind`. Use Tailwind utilities mapped to those tokens; never hardcode raw hex/`rgb()` colours, `!important` overrides, or invent undocumented CSS variables.
- **Never hand-edit** `Mycelium.Forge/wwwroot/css/app.css` or `Mycelium.Forge/Styles/Generated/*` — both are build outputs produced by `Directory.Build.targets` (standalone Tailwind CLI, SHA-256 verified, no Node required for CSS builds).

## Key conventions

- **Paths are ALWAYS repo-relative — NEVER absolute**, in every authored artifact (comments, XML docs, messages, commits, PRs, issues). Forward slashes.
- Every `.cs` / `.razor` file opens with the Starion Apache-2.0 header defined in `.editorconfig` (`file_header_template`).
- Follow `.sln.DotSettings` and `.github/CONTRIBUTING.md`: block-scoped namespaces, `using` directives **inside** the namespace (System first, blank line between root groups), `this.` on instance members, no `_` prefix, no regions, no `internal`, no local functions, no abbreviations (`service`, `repository`, `context` — `iid` is allowed), always use `nameof(...)` instead of property name strings.
- Keep method declarations and invocations on a single line by default (split across 2–3 lines only if very long, never one line per parameter).
- C# 14: `field` keyword in reactive setters; `extension(...)` blocks for extension methods, one `<Type>Extensions` file per extended type.
- Initialize dictionaries with `{ { key, value } }`, not `{ [key] = value }`.
- Prefer `Count` / `Length` / `IsEmpty` over `Enumerable.Any()`.
- Nullable reference types are **disabled** (`DEVELOPMENT_STANDARDS.md` §1.11, stance 1): do not use nullable annotations on reference types (classes, interfaces, strings) or add `#nullable enable`. Nullable value types (`Guid?`, `int?`, `DateTime?`) are allowed.
- CI workflows: `CodeQuality.yml` (build, tests, JS coverage, SonarCloud), `codeql-analysis.yml`, `nuget-reference-check.yml`, `container-image.yml` (`--sbom=true --provenance=true`), `release.yml`. A feature PR never modifies workflows or Sonar configuration unless scoped to CI.
- License: Apache 2.0.

## Branch & PR workflow (MANDATORY)

Direct commits or pushes to `development` or `main` are **strictly forbidden**. All work lives on a feature/bug branch (`feat/GH<n>-<slug>` or `bug/GH<n>-<slug>`, commit prefixes `Feat #<n>` / `Fix #<n>`).

1. **NEVER commit to `development` or `main`.**
2. **Do NOT create branches, commit, push, open PRs, or merge** unless explicitly and clearly asked by the user. If unsure, ask first — the user owns branches, commits, and pushes.
3. When rebasing is requested, rebase onto the parent branch the current branch was created from (typically `origin/development` or `origin/main`) and verify the local Build & Test gate is green.
4. Never use `--no-verify` and never force-push to `development` or `main`.

## Comments & Documentation

- Write inline comments sparingly in production code: prefer clear names and extracted methods over narration; comment only non-obvious constraints or intent.
- XML docs are required on every production type and member (`<summary>`, `<param>`, `<returns>` where applicable; properties and fields need `<summary>`).
- **Do not use `/// <inheritdoc />`** — copy and adapt the documentation from the base class or interface.
- Test projects are exempt from XML docs (see `TESTING.md`).

## Project-specific overrides of `DEVELOPMENT_STANDARDS.md`

| § | Override | Why |
|---|---|---|
| 1.1 | Reactive properties use the C# 14 `field` keyword in their setter | `RaiseAndSetIfChanged` requires a `ref` to backing storage |
| 1.2 | For a new local variable created from a LINQ query, prefer `var items = query.ToList();` / `.ToArray();` over explicit `List<T> items = [.. query];` | Preserves `var` inference while keeping collection expressions (`[...]`, `[]`) where the target type is already known |
| 1.4, 3.2 | Always use `Assert.That` (never `Assert.ThrowsAsync` / `Assert.ThatAsync`) and never pass Assert description strings; do not add null-guard tests for downstream layers (ViewModels, internal services) that trust entry-boundary validation | Aligns with `TESTING.md` and entry-boundary validation rules |
| 1.8 | Follow `Mycelium.Forge.sln.DotSettings` member ordering in production code, and `fields/properties → [SetUp] → [TearDown] → [Test]` in fixtures | Matches ReSharper cleanup profile and repository test layout |
| 1.11 | Nullable reference types are **disabled** (stance 1); do not use nullable reference annotations or `#nullable enable` (existing projects with `<Nullable>enable</Nullable>` are pending alignment to `disable`) | Single consistent stance across the solution |
| 2 | Do not use local functions or `internal` access modifiers | Codebase convention (use `private` helper methods instead) |
| 5.1 | Razor components document their class and members in `.razor.cs`; `.razor` files never contain `@code {}` | Logic and XML docs live in code-behind |
| 5.2 | Sequential `// Case 1: ...`, `// Case 2: ...` comments are used inside multi-case test methods | Keeps combined `Verify{MethodName}` tests readable |
| 6.3 | Repository source files use **UTF-8 with BOM and CRLF** | Matches repository encoding and cleanup tooling |
| 8.1 | The agent does not create branches, commit, or push unless explicitly asked by the user | The user owns branch lifecycle, commits, and pushes |
