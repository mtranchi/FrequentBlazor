# packages/dotnet/frequent_blazor/FrequentBlazor.Client

Shared Razor Class Library of reusable Blazor UI. First (and so far only) piece: `AutoForm`, a reflection-driven form generator — the successor to an older "FormFactory" pattern from a prior project that was hard to follow because it did raw reflection (`PropertyInfo.GetValue`/`SetValue`) inline with rendering and hand-rebuilt Blazor's binding plumbing via reflection.

Currently used by: LandlordApp.Client
Future use: any Blazor app in this monorepo, and publicly — this package (together with its `FrequentBlazor.Server` sibling) is mirrored out to a public GitHub repo, `FrequentBlazor` (github.com/mtranchi/FrequentBlazor), under an MIT license. The monorepo here stays the actual development workspace; the public repo is a one-way sync, not the source of truth.

## Standing rule: every commit that touches this package gets synced and pushed to the public mirror too

**Don't let the mirror drift the way it did from 2026-07-07 to 2026-09-29** — the standalone repo sat at its original extraction commit for ~2.5 months (missing the `AutoForm`/`EditForm` → `FormComponents/` reorg, several new components, and a real bug fix) because nothing prompted a sync at the time each change was committed here. When a commit in this monorepo touches anything under `packages/dotnet/frequent_blazor/` (either project), the same commit's push includes syncing that change out to the standalone repo — not a separate, later cleanup pass.

Concretely, from `C:\Users\Mtran\source\repos\FrequentBlazor` (the standalone clone, remote already configured):
```
robocopy "C:\Users\Mtran\myClaudeDevApps\packages\dotnet\frequent_blazor" "C:\Users\Mtran\source\repos\FrequentBlazor" //MIR //XD .git bin obj //XF .gitignore //NFL //NDL //NJH
```
`/MIR` mirrors deletions too (a file removed/renamed in the monorepo copy gets removed here, not left stale) — the `//` doubling is a Git-Bash-specific escape so MSYS doesn't mangle the `/MIR`/`/XD`/`/XF` flags into paths; use single slashes from PowerShell or cmd instead. Then build + test the standalone copy before committing (it has its own `.Tests`/`.A11yTests` projects — a change that only got verified against the monorepo's copy hasn't actually been verified against what ships publicly, since the two copies' `RepositoryUrl`/package metadata differ and it's a genuinely separate `dotnet build`). Commit with a message describing what changed (not just "sync"), then `git push`.

## Design — three deliberately separate layers

1. **One-time inspection, cached per Type** (`FormMetadataCache`) — reflects over a model's public properties exactly once per `Type` (via `ConcurrentDictionary<Type, IReadOnlyList<FormFieldMetadata>>`), building a `FormFieldMetadata` per supported property. This is the *only* place real reflection happens.
2. **Compiled accessors, not raw reflection calls** (`PropertyAccessor`) — builds a `Func<object, object>`/`Action<object, object>` per property via expression trees, compiled once. Every subsequent read/write during rendering is a normal delegate call, not a `PropertyInfo.GetValue`/`SetValue` call — this is what keeps a generically-built form fast.
3. **The field components are genuine subclasses of the native Blazor input components, not wrappers around them** — `Fields/TextInput : InputText`, `TextAreaInput : InputTextArea`, `NumberInput<TValue> : InputNumber<TValue>`, `DateInput<TValue> : InputDate<TValue>`, `CheckboxInput : InputCheckbox`, `SelectInput<TValue> : InputSelect<TValue>`. Because they're real subclasses, `Value`/`ValueChanged`/`ValueExpression`/`AdditionalAttributes` are the same *inherited* parameters, not redeclared — `<TextInput @bind-Value="model.Name" />` behaves exactly like `<InputText @bind-Value="model.Name" />` would, standalone, with no AutoForm involved at all. Each one adds a `DisplayName` label + `ValidationMessage` wrapper by overriding `BuildRenderTree` and calling `base.BuildRenderTree(builder)` for the actual `<input>` — the framework's own rendering/parsing/validation logic (`TryParseValueFromString`, etc.) is untouched and reused, not reimplemented. `AutoForm` mounts these the same way as before (via `DynamicComponent` + `MakeGenericType`, reflection's only remaining job at render time), additionally setting each component's optional `Field`/`Model` parameters. Set either `Value` directly (standalone use) or `Field`+`Model` (AutoForm-driven use), not both.

This split is the actual fix for "hard to follow": the reflection-feeling code is fully contained in layer 1 (and it's boring, isolated, and cache-friendly), and the field components read like normal Blazor subclassing because that's exactly what they are.

### Three real bugs this design tripped over, caught only by actually running it (not just compiling)
- **`Field`/`Model` have to be applied in `SetParametersAsync`, not `OnParametersSet`.** `InputBase<T>.SetParametersAsync` checks that `ValueExpression` is already set *before* a derived component's `OnParametersSet` ever runs — computing it there throws first. Each `*Input` component overrides `SetParametersAsync`, inspects the incoming `ParameterView` for `Field`/`Model` directly, and sets `Value`/`ValueChanged`/`ValueExpression` before calling `base.SetParametersAsync(parameters)`.
- **`ValueExpression` must be a genuine `model.Property` expression tree, not one built from the compiled `Getter` delegate.** `InputBase<T>` internally calls `FieldIdentifier.Create(ValueExpression)`, which only accepts a simple member-access expression — wrapping `Field.Getter(model)` in a lambda produces a cast/method-call expression that `FieldIdentifier` rejects outright. `FormFieldMetadata` keeps the raw `PropertyInfo` alongside the compiled accessors specifically so `PropertyAccessor.BuildValueExpression<TValue>(property, model)` can build a real `Expression.Property` tree for this one purpose, while `Getter`/`Setter` stay delegate-based for actually reading/writing.
- **Don't name your own `[CascadingParameter] EditContext` field "CascadedEditContext".** `InputBase<T>` already declares a private cascading parameter with exactly that name internally; a derived class redeclaring the same name (parameter matching is case-insensitive) throws `"declares more than one parameter matching the name"`. Named `AmbientEditContext` instead.

All three were only found by actually running the accessibility test end-to-end against a real rendered page (see below) — every one compiled cleanly and only failed at runtime.

## `InputKind` — what's supported today

Text, TextArea (string with `[MaxLength]` over 256), Number (int/decimal/double/float/long/short/byte and nullable forms), Date (DateOnly/DateTime and nullable forms), Checkbox (bool), EnumSelect (any enum). `FormMetadataCache.IsSupportedScalarType` silently skips anything else — notably `Guid` (almost always a foreign key) and navigation properties/collections. Picking a *related* record (the old system's "select from a sibling collection" feature) needs a dedicated select-source feature, deliberately deferred rather than bolted on here.

## `FormIgnoreAttribute`

Excludes a property from the generated form even though it's a normal public settable property — e.g. a UI-only flag with its own dedicated control elsewhere on the page. Properties marked `[NotMapped]` are already skipped without needing this too.

## Usage

```razor
<AutoForm Model="myRoom" OnValidSubmit="Save">
    <button type="submit" class="btn btn-primary">Save</button>
</AutoForm>
```

Every public, supported-type property on `myRoom` gets a labeled input with validation wired up via `DataAnnotationsValidator`, driven entirely by the `[Required]`/`[MaxLength]`/`[Display]` attributes already on the entity — no per-field markup to write or maintain.

## `EditFormEnhanced`

`FormComponents/EditFormEnhanced.cs` — a genuine subclass of the native `EditForm` (same relationship as the `*Input` components above: `Model`/`EditContext`/`OnValidSubmit`/`OnInvalidSubmit`/`OnSubmit` are inherited, not redeclared), adding three things wrapped around the base rendering: auto-focus on the first field, scroll-to-first-invalid-field on a failed submit, and a guard against navigating away with unsaved changes (via the built-in `NavigationLock`, checking `EditContext.IsModified()`). `AutoForm` uses this instead of a plain `EditForm` internally. **Auto-focus is a parameter (`AutoFocus`, default true) on both `EditFormEnhanced` and `AutoForm`; set it false on any form that is on the page at load (not behind a button), because focusing it can scroll the page down (owner, 2026-12-04). Leave it on for a form the user just opened and for a login page whose only job is the form.**

One thing worth knowing: the unsaved-changes check reads `EditContext.IsModified()` off the inherited `EditContext` property. Whether that property actually reflects the internally-created context when only `Model` is supplied (as `AutoForm` does) — versus staying null in that case — wasn't confirmable via documentation search. **This needs a real browser test before being trusted**, not just a clean compile.

## `Notifications` — ported from the prior project, with real fixes applied

- **`SwitchInput`** (`FormComponents/Fields/SwitchInput.razor`, added 2026-12-03) — a standalone Bootstrap switch (`form-check form-switch`, a real `<input type="checkbox" role="switch">` with a `<label for>`) for a setting that takes effect the moment it is flipped, with no Save button. Unlike `CheckboxInput` it is NOT an EditForm field (no `EditContext`, no model): `Value`/`ValueChanged`, `Label`, optional `HelpText` (tied by `aria-describedby`), `Disabled`, `CssClass`, `Id`. Use it optimistically (set your own value first, await the save, put it back on failure): Blazor only repaints a checkbox when `Value` changes between two renders, so a rejected change otherwise leaves the box flipped. Used by `devops_blazor`'s master switches and LandlordApp's reminder switches.
- **`ConfirmDialog`** — awaitable modal confirm (`await dialog.ConfirmAsync("Delete?", "Are you sure?")` instead of wiring up show/hide state and a callback yourself). Three concrete improvements over the version this was ported from: it uses the native `<dialog>` element instead of a hand-rolled Bootstrap-modal div, which gives focus trapping and focus-restore-on-close for free (real accessibility behavior the original never had) plus a native `::backdrop` instead of a manual `rgba()` overlay div; it uses a `TaskCompletionSource<bool>` instead of a `while (...) await Task.Delay(100)` polling loop (removes up to 100ms of pointless latency); and `ConfirmAsync(string, string)` renders the message as plain text via `RenderTreeBuilder.AddContent` — never a `MarkupString` cast — closing off the stored-XSS pattern found in the prior project's equivalent. A `RenderFragment` overload exists for genuinely rich content, but that makes raw HTML the caller's own explicit choice, not this component's default. **Worth a real browser test before trusting fully:** ESC natively dismisses a `<dialog>` without going through this component's own button-click code, so `@onclose` is relied on as the one place that resolves the awaited `Task` in every case — that specific binding wasn't confirmable via documentation search.
- **`NotificationService`/`Notice`/`NotificationDisplay`** — a toast queue, including the "turn a failed HTTP response directly into a readable error toast" idiom (`NotifyIfUnsuccessfulAsync`) worth keeping from the prior project. Registered **scoped, not singleton** — singleton would leak one user's notices into every other user's browser if this package is ever used from a Blazor Server app (costs nothing in Blazor WebAssembly, where scoped and singleton behave the same). `NotificationDisplay` renders `@notice.Message` as plain interpolated text — the same XSS fix as `ConfirmDialog`, applied to the log-viewer-style component where the prior project's actual vulnerability was found (a spoofable request header rendered as raw HTML).
- **`ApiService`/`Spinner`** — a typed `HttpClient` wrapper that automatically shows/hides `Spinner` around each call and turns a failed response into a `NotificationService` toast, so calling code doesn't repeat that boilerplate. Register via `services.AddFrequentBlazorNotifications(apiBaseAddress)`.

The prior project's `HtmlSanitizerService` was **not** ported here — it's server-side (sanitizes HTML before it's stored/rendered), so it lives in the `FrequentBlazor.Server` sibling project instead, decoupled from that prior project's app-specific models. The prior project's embedded Todo/ContactMessage feature pages were deliberately left behind entirely — app-specific business logic, not reusable infrastructure a general-purpose UI/server package should carry.

## Media/ImageShrinkerFileInput — client-side photo compression before upload, NOT YET VERIFIED end-to-end

A self-contained two-file component (`ImageShrinkerFileInput.razor` + colocated `.razor.js`) that shrinks a selected image (e.g. a multi-MB phone photo) down toward a target size (`MaxSizeMb`, default 0.05 = 50 KB) entirely client-side before it ever reaches C#. Renders a native `<input type="file" class="form-control">` (Bootstrap styling, no custom CSS) and reads the file directly in JS — the original bytes never cross into .NET at all, only the final compressed result does (via `[JSInvokable] OnCompressedFromJs`). The actual compression is done by loading `browser-image-compression` (v2.0.2, pinned) from jsDelivr at runtime — checked-if-already-loaded first, so multiple instances on one page don't double-inject the script — rather than a hand-rolled canvas implementation or a .NET image library (SixLabors' own guidance is that ImageSharp isn't recommended inside Blazor WebAssembly: client-side WASM is interpreted with no SIMD, making compute-heavy encoding slow there).

**Status: NOT YET VERIFIED end-to-end, and this is the second implementation attempt.** The first attempt (`ImageCompressor`/`CompressionPlan`, since deleted — routed the original file through .NET via `IBrowserFile.OpenReadStream()` before sending it back out to JS via `DotNetStreamReference`) had its Playwright verification test hang indefinitely with zero JS console output, even at tiny image sizes — ruling out a performance explanation. This redesign was independently worth doing (half as many interop hops for the large payload, none at all in the C#-bound direction, and using a well-established library instead of hand-rolled canvas code) but its *own* Playwright test (`FrequentBlazor.Client.A11yTests/ImageShrinkerFileInputTests.cs`) exhibits the **identical symptom** — despite sharing almost no code with the first attempt (different file-read mechanism, different JS entirely, no `DotNetStreamReference` in this direction at all).

One real finding from isolating this: a from-scratch diagnostic confirmed Playwright's `SetInputFilesAsync` + a native `change` listener works correctly and instantly (~1s) against a plain, non-Blazor HTML page in this same environment — so the failure is **not** Playwright, not this sandbox's networking, not the `"import"` JS-module-loading convention (already proven working elsewhere in this same harness for `ConfirmDialog`/`EditFormEnhanced`), and not either implementation's specific interop payload direction, since both totally different designs fail identically. That leaves something specific to this Blazor Server test harness's interactive-circuit rendering for this component — most likely something about `OnAfterRenderAsync` timing, or the raw `<input>` element (bypassing Blazor's own `@onchange`/`InputFile` machinery) not surviving Blazor's diffing the way expected. **Not yet isolated. Next session should pick up the debugging from exactly this point** — the file-input-mechanics-work-standalone finding rules out a whole class of explanation and shouldn't need re-proving.

## `Navigation/NavigationDrawer` — a left-anchored slide-out menu (Android/Material "navigation drawer")

Renders its own hamburger toggle button plus the slide-out panel and backdrop, built entirely on Bootstrap's vendored `.offcanvas`/`.offcanvas-start` CSS via plain class toggling from C# state — no `bootstrap.bundle.js`, same as everything else in this package (see "Vendored Bootstrap CSS" below). Since that means Bootstrap's own JS focus-trap/backdrop lifecycle isn't available, both are hand-rolled without any custom JS: Escape closes it via a plain `@onkeydown`, and focus moves to the panel's close button on open / back to the toggle button on close via Blazor's built-in `ElementReference.FocusAsync` (a framework API, not hand-written JS).

```razor
<NavigationDrawer Title="MyApp">
    <MyAppNavLinks />
</NavigationDrawer>
```

Deliberately takes `ChildContent` rather than owning the link list itself — the drawer shell is reusable across every app in the monorepo, but each app's own nav links are app-specific (roles, routes) and belong in that app's own component (e.g. LandlordApp's `NavigationDrawerLinks.razor`), passed in as the child content. Usually placed once, in a layout's persistent chrome (e.g. `MainLayout.razor`), not per-page.

## Vendored Bootstrap CSS + Bootstrap Icons

`wwwroot/bootstrap/css/bootstrap.min.css` (+ `.map`) and `wwwroot/bootstrap-icons/` (icon font: `bootstrap-icons.min.css` + `fonts/bootstrap-icons.woff2`/`.woff`) are vendored here — built CSS/font artifacts only, no SCSS source, no JS — per the monorepo's no-CDN rule (`packages/dotnet/frequent_blazor` is the one place these live; every consuming app references them via this package's static web assets rather than each vendoring its own copy). Both are MIT-licensed (Bootstrap: The Bootstrap Authors; Bootstrap Icons: The Bootstrap Authors), compatible with this package's own MIT license and safe to redistribute in the public `FrequentBlazor` mirror.

**Deliberately CSS-only, no `bootstrap.bundle.js`.** Interactive components that Bootstrap normally drives via its JS bundle (navbar collapse, modals, dropdowns, accordions) are instead built as ordinary Blazor components toggling CSS classes from C# state (`@onclick` flips a bool bound to a `show`/`collapse` class) — no JS interop needed for any of that. The one real gap this leaves: **no Popper-backed tooltips/popovers** — those depend on Bootstrap's JS bundle for dynamic viewport-aware positioning, which isn't something plain CSS can replicate. Revisit (vendor `bootstrap.bundle.min.js` + its map) only if a real need for tooltips/popovers comes up; don't add it speculatively.

A consuming app's host document (e.g. LandlordApp's `api/Components/App.razor`) references these via:
```html
<link rel="stylesheet" href="_content/FrequentBlazor.Client/bootstrap/css/bootstrap.min.css" />
<link rel="stylesheet" href="_content/FrequentBlazor.Client/bootstrap-icons/bootstrap-icons.min.css" />
```
`_content/FrequentBlazor.Client/...` works because static web assets flow transitively through `ProjectReference`s in the SDK — the host app doesn't need to reference this package directly, only whatever Client project already does.

To update either version: re-download the matching npm tarball (`bootstrap`, `bootstrap-icons`), pull only `dist/css/bootstrap.min.css`(+`.map`) and `font/bootstrap-icons.min.css` + `font/fonts/*.woff*` out of it, and overwrite the files above in place — don't vendor the rest of either package's dist output.

## `Loading/AppStartupUi` — loading screen, startup-failure message, `#blazor-error-ui` (2026-12-02)

Put `<AppStartupUi SplashImageUrl="icons/icon-512.png" />` in App.razor's `<body>` right above `<Routes>` (needs `@using FrequentBlazor.Client.Loading`; Bootstrap must be in the head). Static HTML, so it paints before the .NET runtime downloads. `SplashImageUrl` is optional (no URL means no `<img>` at all, so no broken image); `Message` defaults to "Loading…".
- **Loading screen:** full-screen cover, optional image, Bootstrap spinner, `role="status"`. An inline script removes it when Blazor renders its first element (the element right after Blazor's `<!--Blazor:...-->` marker; an element injected elsewhere, e.g. by a browser extension, does not count). After 20 s it adds a Reload button but keeps the spinner (slow is not failed).
- **Startup failure:** a failed framework script or runtime download (unhandled rejection/error mentioning `_framework`, `dotnet`, `download '...'`) reloads once by itself (at most once a minute, tracked in `sessionStorage`), then replaces the spinner with "The app couldn't finish loading" and a Reload button (`role="alert"`). Found when `System.*.wasm` failed to download in Firefox ("NetworkError") and the page just stayed blank; a plain reload fixed it.
- **`#blazor-error-ui`:** the Microsoft template's "An unhandled error has occurred. Reload" bar (Bootstrap `alert-danger`, theme-aware, dismiss button), which Blazor's own script reveals on an unhandled exception after startup. Don't also put one in a layout (the TestHarness keeps its own).
- Used by LandlordApp (with the 512 icon) and MyDeadMansSwitch (no image). Browser-tested 2026-12-02 on LandlordApp's local test copy in dark mode: normal load, framework script blocked, simulated download rejection. Not tested in Firefox or on a phone. Sh10 (outside this repo) does not have it yet.

## Accessibility — verified, not just self-reviewed

`FrequentBlazor.Client.TestHarness` (a minimal Blazor Server host with one page, `/sample-form`, rendering `AutoForm` against a model exercising every `InputKind`) plus `FrequentBlazor.Client.A11yTests` (Playwright + `Deque.AxeCore.Playwright`) together are a real, passing, tool-verified accessibility test — not a manual review. Getting it running end-to-end surfaced two real issues along the way, both fixed in the harness rather than the library (since they were about the bare test page, not `AutoForm`'s generated markup): missing `<main>` landmark, missing `<PageTitle>`. Run it with `dotnet test` from `FrequentBlazor.Client.A11yTests`; requires Playwright's Chromium binary installed once per machine via the generated `playwright.ps1 install chromium` script in that project's build output.

## `Theme` — light/dark/auto for Bootstrap 5.3

- **`ThemeScript`** — put `<ThemeScript />` in the host page's `<head>` (App.razor, under `<meta charset>`). Emits an inline script (ported from the old Sh10 `App.razor` head script) that sets `<html data-bs-theme>` before first paint from the saved preference (`light|dark|auto`, localStorage key `THEME_KEY`; default `auto` = follow the OS). Improvements over the original: follows live OS changes while in auto, syncs across tabs, survives blocked localStorage, exposes one `window.frequentTheme` object instead of globals. Needs `@using FrequentBlazor.Client.Theme` in App.razor (it's outside the Client project's own `_Imports`).
- **`ThemePicker`** — Auto/Light/Dark `<select>` calling `frequentTheme.get/set`; already placed in `NavigationDrawer`, so apps using the drawer get it free. Does nothing without `ThemeScript` in the head.
- Don't use `bg-light`/`text-dark`/`table-light`/`btn-light` in markup: they stay light in dark mode. Use `bg-body-secondary`/`text-body`.
- Not yet verified in a real browser (build + package tests only).

## Phone numbers
Input: `PhoneInput` (live mask). Display: `Display/PhoneNumberDisplay.razor` (`Value`, optional `Link` for a `tel:` anchor), or `PhoneNumberMask.FormatForDisplay` / `ToDialable` when text is built in C#. Never print a raw stored phone string; US/Canada shows `(555) 123-4567`, a leading `+` gets loose international groups, unrecognised shapes are shown as stored.
