# FrequentBlazor

Reusable Blazor UI components and paired server-side infrastructure, by [Michael Tranchida](https://sentienthumans.com).

## Packages

- **`FrequentBlazor.Client`** — Blazor UI components, headlined by `AutoForm`: a reflection-driven form generator that renders a full form directly from your model's `DataAnnotations` (`[Required]`, `[MaxLength]`, `[Display]`), no per-field markup required. Also includes standalone form inputs (`TextInput`, `TextAreaInput`, `NumberInput`, `DateInput`, `CheckboxInput`, `SelectInput`) usable independently of `AutoForm` in any hand-built `EditForm`, plus `EditFormEnhanced`, `ConfirmDialog`, a toast notification system, and an image-compression file input.
- **`FrequentBlazor.Server`** — generic server-side infrastructure paired with the client components (currently: `HtmlSanitizerService`).

See each project's own `CLAUDE.md` for design notes and usage.

## Usage

```razor
<AutoForm Model="myModel" OnValidSubmit="Save">
    <button type="submit" class="btn btn-primary">Save</button>
</AutoForm>
```

## License

MIT — see [LICENSE](LICENSE).

## Settings

Keep any app setting in one table as JSON, typed by a C# class that implements `ISetting`. `FrequentBlazor.Server` has the entity, the store and the endpoints (`MapSetting<T>()`, `Dev` role); `SettingsEditor` in `FrequentBlazor.Client` builds the edit form from the class.
