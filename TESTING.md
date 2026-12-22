# TESTING.md — Test conventions for Mycelium Forge

> **When to read this file:** whenever you write or modify a test in any `Mycelium.Forge*.Tests/` project, `Mycelium.Forge.Tests.JavaScript/`, or `Mycelium.Forge.EndToEndTests/`. It is the authoritative companion to `AGENTS.md` for everything test-related.

---

## 1. Framework and layout

- **Framework:** NUnit 4 (`[TestFixture]`, `[Test]`, `[TestCase]`, `[TestCaseSource]`, `NUnit.Analyzers`), **bUnit** for Blazor components, **Moq** for test doubles, **coverlet** / `dotnet-coverage` for coverage, **Testcontainers** for PostgreSQL 18 and Garage integration tests, **Playwright** for E2E tests, and **`node:test`** for `forgeInterop.js`.
- **Layout:** Mirror the production namespace and folder structure:
  - `Mycelium.Forge/ViewModels/Publish/PublishViewModel.cs` → `Mycelium.Forge.Tests/ViewModels/Publish/PublishViewModelTestFixture.cs`
  - `Mycelium.Forge/Components/Pages/AccountSettings/AccountSettings.razor` → `Mycelium.Forge.Tests/Components/Pages/AccountSettings/AccountSettingsTestFixture.cs`
  - `Mycelium.Forge.Dal/Services/ScopeService.cs` → `Mycelium.Forge.Dal.Tests/Services/ScopeServiceTestFixture.cs`
- **Naming:** `{ClassName}TestFixture.cs`. Always check if a fixture for the class already exists and append to it; never create duplicate fixtures for the same class.
- **Global `NUnit.Framework` using:** Already imported via `<Using Include="NUnit.Framework" />` in test `.csproj` files — do not add redundant `using NUnit.Framework;`.

## 2. Fixture structure & naming

- **File order:** fields/properties, `[SetUp]`, `[TearDown]`, `[Test]` methods.
- Declare fields without initialisers; construct mocks, test data, and the subject under test in `[SetUp]`. Use a generic `[SetUp]` for common arrangement and add per-case setup only where needed. No fixture constructor and no `InstancePerTestCase`.
- Dispose any disposable subject, `SourceList<T>`, rendered provider, or `BunitContext` in `[TearDown]` (use `public async Task TearDown()` when awaiting `DisposeAsync()`).
- **One `[Test]` per method under test (default):** Name it `Verify{MethodName}` (e.g., `VerifyInitializeViewModel`, `VerifyOnEditDisplayName`, `VerifyPublish` — never `Method_WhenX_ShouldY`). Cover all cases of that method in the single test.
- **Sequential multi-case layout:** Structure multi-case tests with `// Case 1: ...`, `// Case 2: ...`, keeping each case's arrange, act, and assertions/verifications together rather than arranging all cases up front.
- **XML docs in test fixtures are not required** (exempt from `DEVELOPMENT_STANDARDS.md` §5.1).
- When editing an existing fixture, read its setup and existing tests first; when creating a new fixture, follow sibling fixtures of the same layer.
- For methods with many conditions, prioritize covering all outputs over enumerating every redundant input combination.
- `Mycelium.Forge.Tests/SetupFixture.cs` initializes `RxAppBuilder.CreateReactiveUIBuilder().BuildApp()` once per assembly — do not repeat it in individual fixtures.

## 3. Validation boundary in tests

- Respect the validation separation defined in `MVVM.md`: test null, empty, and invalid-format input guards at the **entry boundary** (Components/Dialogs, Carter API endpoints, or public DAL `ServiceBase<T>` contracts).
- Do **not** add null/empty parameter guard tests for downstream ViewModels or internal helpers that trust inputs already validated upstream.

## 4. Assertions

- **Always use `Assert.That(...)`** — never classic or dedicated assertion forms (`Assert.Throws`, `Assert.ThrowsAsync`, `Assert.ThatAsync`, `Assert.IsTrue`, `Assert.IsFalse`, `Assert.AreEqual`, `Assert.IsNull`).
- **Never pass Assert description messages.**
- Wrap **two or more consecutive** assertions or `mock.Verify(...)` calls in `using (Assert.EnterMultipleScope())`; never wrap a single assertion.
- Prefer `Assert.That(list, Has.Count.EqualTo(n))` / `Is.Empty` over `Assert.That(list.Count, Is.EqualTo(n))`.
- Prefer indexers (`result[0]`, `result[^1]`) over `.First()` / `.Last()`, `Is.SameAs` for reference identity, `Is.EquivalentTo([...])` when order does not matter, and C# collection expressions (`[...]`).
- Hoist constant array literals passed repeatedly in a fixture to `private static readonly` fields (`S3878`, `CA1861`).
- Always use `nameof(...)` instead of string property names in tests.
- Compare `ErrorOr` failures by error `Type`, `Code`, or `Description`, not by reference equality.

## 5. Mocks & test data

- Use **Moq** with default (loose) `Mock<T>` per repository convention — do not introduce `MockBehavior.Strict`.
- Because `default(ErrorOr<T>)` evaluates as success (`IsError == false`), explicitly `Verify(...)` critical write, delete, and permission calls so unmatched setups cannot silently pass.
- In `Setup(...)` and `Verify(...)`, **always pass all parameters explicitly** (including optional parameters such as `CancellationToken` or boolean flags — no hidden defaults).
- **No reflection and no hand-written stub classes (`Stub*`).** For abstract types or interfaces in test data, use a concrete DTO/implementation (e.g., `Package`, `Organization`, `Account`, `UserContext`).
- Keep test data minimal — set up only what the test context and assertions require. Use synthesized, non-PII placeholders (`starion`, `example.org`, `test-pkg`).
- New and modified production code targets **≥ 80% line coverage**, Razor components and `forgeInterop.js` included.

## 6. ViewModel tests

- Test ViewModels **directly without bUnit**: construct in `[SetUp]` with mocked services and invoke their methods/properties directly.
- For each ViewModel method, cover:
  1. Happy path (state updates, reactive collections / `SourceList<T>`, service invocations, `INotificationService` notifications, cache invalidation).
  2. Operation failure (`ErrorOr` error returned by a service — state remains coherent, error logged/notified, failure returned if applicable).
  3. Operation throws (where the ViewModel handles exceptions, e.g., `PackageContentsTabViewModel` cancellation/failure handling).
- Cover reactive chains (`WhenAnyValue` property synchronization, `.Switch()` cancellation on rapid selection change).
- Never use `BunitContext`, `NavigationManager`, `DialogService`, or `IJSRuntime` in a ViewModel test.
- Dispose `DisposableViewModel` subjects in `[TearDown]`.

## 7. Component tests (bUnit)

- Hold `private BunitContext context;` as a field, create it in `[SetUp]`, and dispose with `await this.context.DisposeAsync();` in `public async Task TearDown()`. Never inherit `BunitContext`.
- Register BlazorBlueprint services (`AddBlazorBlueprintPrimitives()`, `AddBlazorBlueprintComponents()`) and set `this.context.JSInterop.Mode = JSRuntimeMode.Loose` when Blueprint JS interop runs; mock `IJsInterop` explicitly when asserting Forge interop calls.
- Mock the component's `I*ViewModel` and register it with `this.context.Services.AddSingleton(this.viewModelMock.Object)`.
- Focus coverage on the code-behind (`.razor.cs`). **Methods invoked from `.razor` markup must be triggered through the rendered `.razor` UI**, never by calling `Instance` handlers directly.
- Name rendered components descriptively (e.g., `accountSettingsPage`, `addressDialog`), **never `cut`**.
- Locate child components using `Mycelium.Forge.Tests/TestHelpers/ComponentExtensions.cs`:
  ```csharp
  var saveButton = dialog.FindComponents<BbButton>().FirstOrDefault(x => x.Instance.HasId("address-submit-button"));
  Assert.That(saveButton, Is.Not.Null);
  ```
  If an interactive component lacks an `id`, add a unique `id` in the `.razor` file so tests can target it cleanly.
- Render `<BbDialogProvider />` when testing dialogs opened through `DialogService`, and dispose it in `[TearDown]`.
- Do **not** assert on styling or CSS classes (layout, spacing, colours), except when testing a parameter or helper method whose purpose is to produce or forward CSS classes.

## 8. Code-generation & serialization contract tests

- **`Mycelium.Forge.Generator.Tests`:**
  - Read the XMI model exclusively through `GeneratorSetupFixture.XmiReaderResult` (lazy singleton over `Mycelium.Model.Forge` + `Mycelium.Model.CommonPrimitives`).
  - `ExpectedOutputTestFixture` verifies byte-for-byte parity against reviewed goldens under `Expected/AutoGen*/` — never update goldens blindly to make a test pass; review the generated diff first.
  - `*RegenerationTests` stage regenerated output into `bin/.../_Forge.*/`.
- **`Mycelium.Forge.Serializer.Json.Tests`:**
  - `ContractRoundTripTestFixture` verifies full JSON round-trips for every generated DTO and enum. Extend it whenever new types or projections are added to the model.

## 9. Integration, storage & end-to-end tests

Tag fixtures requiring external infrastructure so CI and server-free local runs can filter them cleanly:

| Category | Project | Infrastructure |
|---|---|---|
| `[Category("Database")]` | `Mycelium.Forge.Orm.Tests` | PostgreSQL 18 via `Testcontainers.PostgreSql` (`BaseIntegrationTestClassFixture`) |
| `[Category("Storage")]` | `Mycelium.Forge.Storage.Tests` | Garage S3 via `Testcontainers` (`BaseGarageIntegrationTestFixture`) |
| `[Category("EndToEnd")]` | `Mycelium.Forge.EndToEndTests` | Playwright against a live Forge host (excluded in `CodeQuality.yml`) |
| `[Category("IgnoreOnCI")]` | Any | Excluded from the CI `.NET` test filter (e.g., `ForgeInteropTestFixture` which CI runs directly via `node --test`) |

- Container-backed fixtures must skip cleanly (`Assert.Ignore(...)`) when no Docker/Podman runtime is reachable.

## 10. JavaScript tests

- All functions in `Mycelium.Forge/wwwroot/js/forgeInterop.js` have test cases in `Mycelium.Forge.Tests.JavaScript/Interop/forgeInteropTestFixture.test.mjs`, executed with Node's built-in `node:test` and `Utils/browserTestSetup.mjs` (zero npm dependencies).
- `Mycelium.Forge.Tests.JavaScript/Interop/ForgeInteropTestFixture.cs` (`[Category("IgnoreOnCI")]`) wraps the Node runner so JS tests can be executed directly from NUnit / IDE test runners; CI runs `node --test` directly and converts `lcov.info` via `Converters/lcovToSonarConverter.mjs`.
- Cover both success and defensive guard branches (missing DOM element, `localStorage` error, failed/redirected `fetch`, non-JSON content type).

## 11. Determinism

- Never depend on machine culture or filesystem/hash enumeration order: use `StringComparison.Ordinal` / `StringComparer.Ordinal` and explicit sorting before comparing.
- Never use `Task.Delay` or `Thread.Sleep` to wait for renders or async work.

## 12. Anti-pattern checklist

- ❌ Hand-written `Stub*` classes, reflection in tests, or mocking concrete classes.
- ❌ Creating a second fixture for a class that already has `{ClassName}TestFixture`.
- ❌ Legacy assertions (`Assert.IsTrue`, `Assert.AreEqual`, `Assert.Throws`, `Assert.ThrowsAsync`, `Assert.ThatAsync`) or Assert description messages.
- ❌ Wrapping a single assertion in `Assert.EnterMultipleScope()`.
- ❌ Omitting optional parameters in Moq `Setup(...)` / `Verify(...)`.
- ❌ Calling `.razor`-wired methods directly on `Instance` instead of triggering them through the rendered UI.
- ❌ Naming rendered bUnit components `cut` or asserting arbitrary layout/styling CSS classes.
- ❌ ViewModel tests requiring `BunitContext`, `NavigationManager`, `DialogService`, or `IJSRuntime`.
- ❌ Inheriting `BunitContext`, fixture constructors, or field initialisers.
- ❌ Editing `AutoGen*` / `AutoGenerated*` files or blindly overwriting `Expected/` goldens to make tests pass.
- ❌ Adding a function to `forgeInterop.js` without matching `node:test` cases.

## 13. Reference fixtures

- `Mycelium.Forge.Tests/ViewModels/Publish/PublishViewModelTestFixture.cs` — ViewModel tested directly without bUnit, multi-case `Verify{MethodName}` layout, reactive property sync, `[TearDown]` disposal.
- `Mycelium.Forge.Tests/ViewModels/PackageDetails/PackageContentsTabViewModelTestFixture.cs` — reactive `WhenAnyValue` + `.Switch()` cancellation, error and exception handling.
- `Mycelium.Forge.Tests/Components/Pages/AccountSettings/AccountSettingsTestFixture.cs` — `BunitContext`, `BbDialogProvider`, `ComponentExtensions.HasId`, triggering `.razor` UI events, `SourceList<T>` disposal.
- `Mycelium.Forge.Serializer.Json.Tests/ContractRoundTripTestFixture.cs` — generated DTO JSON serialization round-trip contract suite.
- `Mycelium.Forge.Generator.Tests/ExpectedOutputTestFixture.cs` — golden-file parity verification for `uml4net` codegen.
- `Mycelium.Forge.Tests.JavaScript/Interop/ForgeInteropTestFixture.cs` & `forgeInteropTestFixture.test.mjs` — NUnit wrapper and `node:test` browser interop suite.
