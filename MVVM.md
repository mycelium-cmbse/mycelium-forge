# MVVM.md — MVVM, ReactiveUI & Blazor Component Conventions

> **When to read this file:** whenever you write or modify a ViewModel (`Mycelium.Forge/ViewModels/`) or Blazor component/dialog (`Mycelium.Forge/Components/`). It is the authoritative companion to `AGENTS.md` for everything UI and MVVM-related.

---

## 1. Core architecture (lightweight ReactiveUI)

**The ViewModel coordinates state, reactive collections, domain calls, and notifications; the Component renders markup, performs first-level input validation, opens dialogs, navigates, and calls JS interop.**

- **Use:** `DisposableViewModel`, `ViewModelComponent<TViewModel>`, `DisposableComponent`, C# 14 `field` with `RaiseAndSetIfChanged(ref field, value)`, DynamicData `SourceList<T>`, `WhenAnyValue`, and `ObservableExtensions.SubscribeAsync`.
- **Avoid:** `ReactiveCommand`, `ReactiveUI.Blazor`, and `ObservableAsPropertyHelper<T>` (`ToProperty`). Blazor rendering is pull-based (`StateHasChanged`), so `OAPH` adds boilerplate, disposal risk, and lazy-subscription traps for no gain — use computed C# properties (`public bool CanSubmit => ...`) or plain reactive properties updated via `WhenAnyValue` instead.
- **Initialization:** `RxAppBuilder.CreateReactiveUIBuilder().BuildApp()` runs once in `Mycelium.Forge/Program.cs` and `Mycelium.Forge.Tests/SetupFixture.cs`. Never initialize ReactiveUI inside individual ViewModels or components.

## 2. ViewModels

- **Base class & disposal:** Inherit `DisposableViewModel` (`ReactiveObject, IDisposable`) whenever a ViewModel owns reactive properties, subscriptions, `SourceList<T>`, or disposable resources (including injected child `IDisposable` ViewModels). Register all owned disposables in `this.Disposables`. Override `Dispose(bool disposing)` only for extra resources (e.g., `CancellationTokenSource`, staged temp files); keep disposal idempotent and always call `base.Dispose(disposing)`.
- **Interfaces:** Define an `I<Name>ViewModel` interface per ViewModel. Extend `IDisposable` when the implementation inherits `DisposableViewModel`; extend `IReactiveObject` only when a consumer requires it.
- **Reactive properties:** Use C# 14 `field` — no private backing field and no extra logic inside getters or setters:
  ```csharp
  public bool IsLoading { get; set => this.RaiseAndSetIfChanged(ref field, value); }
  ```
- **Operations (no `ReactiveCommand`):** Expose clear `async Task` / `Task<ErrorOr<...>>` / `void` methods (`InitializeViewModel`, `UpdateProfile`, `TransferOwnership`).
- **Reactive subscriptions:**
  - `WhenAnyValue(...).Subscribe(...)` for synchronous reactions; `.SubscribeAsync(...)` (`Mycelium.Forge.Extensions.ObservableExtensions`) for async reactions.
  - `.Select(x => Observable.FromAsync(token => ...)).Switch().Subscribe()` only when a newer emission must cancel a superseded in-flight async operation (e.g., switching files in `PackageContentsTabViewModel`).
- **Dynamic collections:** Use DynamicData `SourceList<T>` when the view needs live collection updates (`Organizations`, `Addresses`, `PendingInvitations`), and register it in `this.Disposables`.
- **Notifications & error reporting:** `INotificationService` is a UI-agnostic reactive service (`SourceList<NotificationContent>`) and **is allowed in ViewModels**; the UI decides how notifications render. Standard pattern: the ViewModel notifies user-facing outcomes via `INotificationService`, and additionally returns `Task<ErrorOr<...>>` whenever the component must branch on success/failure (navigate, close/open a dialog, or display an inline field error).
- **Strict UI exclusion:** Never inject Blazor/browser types (`NavigationManager`, `IJSRuntime`, `DialogService`) into a ViewModel.
- **Constructor growth:** Avoid bloating ViewModel constructors; when a ViewModel accumulates too many DAL/permission dependencies, flag it and consider extracting a coordinator service under `Services/` or a dedicated child manager ViewModel.

## 3. Components, dialogs & render modes

- **Render modes (`Components/App.razor`, `docs/design.md` DD-01):** Static SSR is the default. Public, crawlable pages (Home, Packages search, Package/Organization/Account details) stay statically rendered. Pages that must be interactive (Publish, AccountSettings, OrganizationSettings, PackageSettings, ApiKeys, MyPackages, Admin Accounts) and interactive islands opt in explicitly with `@rendermode InteractiveServer`.
- **Code-behind only (no `ReactiveUI.Blazor`):** All logic and XML docs live in `{ComponentName}.razor.cs`. **Never use `@code {}`** in `.razor` files.
- **Markup hygiene:** No complex inline C# in `.razor` markup; put conditional UI (`Disabled`, visibility, formatting, CSS helpers) in properties or methods in `.razor.cs`. Format multi-parameter components with one parameter per line.
- **ViewModel-owning components:** Inherit `ViewModelComponent<TViewModel>` (`@inherits ViewModelComponent<I...ViewModel>`) whenever a component injects its own ViewModel. It inherits `DisposableComponent`, injects `public TViewModel ViewModel`, and disposes `ViewModel` automatically on unmount after component subscriptions when it implements `IDisposable`.
- **Reactive components without an owned ViewModel:** Inherit `DisposableComponent` (e.g., child components receiving a ViewModel via `[Parameter]` or layout/common components subscribing to scoped services) and register subscriptions in `this.Disposables`, bridging to Blazor rendering via `.SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged))`.
- **Event binding:** Bind UI events to component handlers (`OnClick="@(this.OnSaveClicked)"`) that run first-level validation / dialog confirmations and call the ViewModel method.
- **Dialogs:** Never return values through `Close(value)`. Dialogs expose `EventCallback<T> OnResult` (and `EventCallback OnCancel` when needed). Create the callback with `new EventCallbackFactory().Create(...)` before and outside the `parameters` dictionary, keyed by `nameof(<Dialog>.OnResult)`. Never wrap `DialogService.OpenAsync` in `try/catch`.
- **Child components:** Tightly coupled sub-managers and wizard steps may accept a dedicated child ViewModel `[Parameter]` (`AddressesManager`, `PendingInvitationsCard`, `Publish*Step`), and must **not** dispose that ViewModel (the parent ViewModel owns it). Standalone dialogs and generic UI components take data parameters and `EventCallback`.

## 4. Lifetimes & ownership

| Lifetime | Used for | Ownership & disposal |
|---|---|---|
| **Transient** | Page, dialog, and child manager ViewModels (`WebApplicationBuilderExtensions.RegisterViewModels()`) | Because Blazor Server's DI scope lasts for the entire SignalR circuit, components that inject a ViewModel inherit `ViewModelComponent<TViewModel>` (which disposes `this.ViewModel` on unmount after component subscriptions if it implements `IDisposable`), and parent `DisposableViewModel`s add owned child `IDisposable` ViewModels to `this.Disposables`. `DisposableViewModel.Dispose()` is idempotent, so unmount cleanup plus circuit-end DI cleanup is safe. |
| **Scoped** | Circuit-wide shared services (`IUserService`, `INotificationService`, `IThemeService`, `IJsInterop`, `IScopeService`) | Managed by the circuit DI scope — never disposed by components or ViewModels. |
| **Singleton** | Application-wide services (`IForgeContext`, `IFileUploadStagingService`) | Managed by the root container. |

- Do not add null checks for `[Inject]` dependencies or constructor-injected services.

## 5. Validation separation across layers

Validation is split by responsibility so rules are neither duplicated nor skipped:

| Layer | Responsibility | Never does |
|---|---|---|
| **Component / Dialog (entry boundary)** | Immediate inline UX feedback for input shape & confirmation rules (required fields, regex/format, URL format, confirmation text matching) via `ValidationManager` or `InputPromptDialog.ValidateAsync` before invoking the ViewModel. | Throw argument exceptions; call DAL/ORM directly. |
| **ViewModel** | Trusts inputs validated at the component boundary. Coordinates services and performs server-assisted pre-checks when inline UI feedback requires DB/context lookups (e.g., `TransferPackageOwnershipDialogViewModel.ValidateTargetAsync`, `PublishViewModel.Validate`). | Duplicate pure form-shape validation already handled by the component; throw argument exceptions (`ArgumentNullException`, etc.). |
| **Domain / DAL (`ServiceBase<T>`) & API** | Authoritative domain validation (`IDtoValidator<T>` / FluentValidation), authorization (`IPermissionService<T>`), transactional hooks (`BeforeCreate`, `BeforeUpdate`), and public-API argument guards. Enforced for every caller (UI and HTTP API). | Rely on UI validation for correctness or security. |

## 6. Anti-pattern checklist

- ❌ Using `ReactiveCommand`, `ReactiveUI.Blazor`, or `ObservableAsPropertyHelper<T>` (`ToProperty`).
- ❌ Injecting `NavigationManager`, `IJSRuntime`, or `DialogService` into a ViewModel.
- ❌ Putting `@code {}` blocks or complex inline C# expressions in `.razor` files.
- ❌ Injecting a ViewModel directly into a `ComponentBase` / `DisposableComponent` instead of inheriting `ViewModelComponent<TViewModel>` (or disposing a `[Parameter]` ViewModel owned by a parent).
- ❌ Returning dialog results through `Close(value)` or wrapping `DialogService.OpenAsync` in `try/catch`.
- ❌ Throwing argument exceptions in Components or ViewModels, or calling DAL/ORM services directly from a Component.

## 7. Reference implementations

- `Mycelium.Forge/ViewModels/AccountSettings/AccountSettingsViewModel.cs` — `DisposableViewModel`, `SourceList<T>`, owned child `IDisposable` ViewModel (`AddressesManagerViewModel`), `INotificationService` + `Task<ErrorOr<Success>>`.
- `Mycelium.Forge/ViewModels/PackageDetails/PackageContentsTabViewModel.cs` — `WhenAnyValue` + `.Select(...Observable.FromAsync...).Switch().Subscribe()`, idempotent `Dispose(bool)` with `CancellationTokenSource`.
- `Mycelium.Forge/ViewModels/PackageSettings/TransferPackageOwnershipDialogViewModel.cs` — server-assisted inline pre-validation returning `ErrorOr<IScope>`.
- `Mycelium.Forge/Components/Pages/AccountSettings/AccountSettings.razor.cs` — `ViewModelComponent<IAccountSettingsViewModel>`, `SourceList.Connect().SubscribeAsync`, `DialogService` + `EventCallbackFactory` + `InputPromptDialog.ValidateAsync`.
- `Mycelium.Forge/Components/Common/AddressDialog.razor.cs` — `ValidationManager`, `EventCallback<T> OnResult`, `OnCancel`, `DialogReference`.
- `Mycelium.Forge/Components/Pages/PackageSettings/Dialogs/TransferPackageOwnershipDialog.razor.cs` — first-level `ValidationManager` followed by ViewModel `ValidateTargetAsync` inline error display.
