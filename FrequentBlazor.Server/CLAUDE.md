# packages/dotnet/frequent_blazor/FrequentBlazor.Server

Server-side companion to `FrequentBlazor.Client` — generic backend infrastructure that pairs with the UI components, not application business logic. Mirrored to the public `FrequentBlazor` GitHub repo alongside `.Client` (MIT license); the monorepo stays the actual development workspace.

**Scope discipline**: this package holds only genuinely domain-agnostic infrastructure. It deliberately does *not* carry over the app-specific business logic (Todo items/lists, contact-message handling, a `DbContext` abstraction tied to one app's entities) that lived alongside similar helpers in the prior "Frequent" project this was extracted from — that's one app's feature code, not reusable library infrastructure. Add to this package only when a new capability is genuinely generic across any consumer, not because an old project happened to have it.

## `HtmlSanitizerService`

Thin wrapper around `Ganss.Xss.HtmlSanitizer` (NuGet `HtmlSanitizer`) for sanitizing user-submitted HTML before storage/display — e.g. a rich-text field. Zero domain coupling; safe to add as a dependency from any consuming app's own backend. Seeded as this package's first `.Server` piece since it was the one clearly generic capability found in the prior project's server-side helpers.
