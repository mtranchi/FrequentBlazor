using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// A tri-state checkbox for <c>bool?</c> -- ported from the old (pre-FrequentBlazor) Frequent
/// Client's own nullable checkbox, into this package's InputBase-derived/Field+Model
/// architecture. Unlike <see cref="CheckboxInput"/> (a real <see cref="InputCheckbox"/> subclass,
/// since that's <c>InputBase&lt;bool&gt;</c>), this inherits <c>InputBase&lt;bool?&gt;</c>
/// directly and builds its own checkbox markup -- there is no native Blazor InputCheckbox for a
/// nullable bool. A null value renders as the checkbox's native indeterminate state (a dash,
/// via Bootstrap's own <c>:indeterminate</c> styling -- see wwwroot/nullableCheckboxInput.js)
/// rather than defaulting to unchecked, so an unanswered question is visibly distinct from one
/// answered "No" -- pair with <c>[Required]</c> (or equivalent custom validation) on the bound
/// <c>bool?</c> property to force it out of the null state before a form can submit.
/// </summary>
public class NullableCheckboxInput : InputBase<bool?>, IAsyncDisposable
{
    private const string JsModulePath = "./_content/FrequentBlazor.Client/nullableCheckboxInput.js";

    /// <summary>When set, drives Value/ValueChanged/ValueExpression from this field's metadata.</summary>
    [Parameter]
    public FormFieldMetadata Field { get; set; } = null!;

    /// <summary>The model instance <see cref="Field"/> reads/writes, when Field is set.</summary>
    [Parameter]
    public object Model { get; set; } = null!;

    [CascadingParameter]
    private EditContext AmbientEditContext { get; set; } = null!;

    [Inject]
    private IJSRuntime JsRuntime { get; set; } = null!;

    private readonly Guid formInstanceId_ = Guid.NewGuid();
    private ElementReference inputElement_;
    private IJSObjectReference jsModule_;

    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<FormFieldMetadata>(nameof(Field), out var field) && field is not null)
        {
            var model = parameters.GetValueOrDefault<object>(nameof(Model));
            Value = (bool?)field.Getter(model);
            ValueChanged = EventCallback.Factory.Create<bool?>(this, v => field.Setter(model, v));
            ValueExpression = PropertyAccessor.BuildValueExpression<bool?>(field.Property, model);
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        if (Field is not null && string.IsNullOrEmpty(DisplayName)) DisplayName = Field.DisplayName;

        base.OnParametersSet();
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        // Every render, not just the first -- a form reset (e.g. TenantApplicationsPage.razor's
        // resetForm) reuses the same component instance with a fresh null value, which needs the
        // indeterminate display restored just as much as the initial paint does.
        jsModule_ ??= await JsRuntime.InvokeAsync<IJSObjectReference>("import", JsModulePath);
        await jsModule_.InvokeVoidAsync("setIndeterminate", inputElement_, Value is null);
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var id = FieldAccessibility.GenerateId(ValueExpression, formInstanceId_);
        var validationMessageId = $"{id}-validation";
        var isRequired = Field?.IsRequired ?? false;
        var isInvalid = FieldAccessibility.IsInvalid(AmbientEditContext, FieldIdentifier.Create(ValueExpression));
        AdditionalAttributes = FieldAccessibility.BuildInputAttributes(
            AdditionalAttributes, id, validationMessageId, isRequired, isInvalid, "form-check-input");

        InputRenderer.RenderCheckbox(builder, DisplayName, id, validationMessageId, ValueExpression, isRequired, renderInput);

        void renderInput(RenderTreeBuilder b)
        {
            b.OpenElement(0, "input");
            b.AddMultipleAttributes(1, AdditionalAttributes);
            b.AddAttribute(2, "type", "checkbox");
            b.AddAttribute(3, "checked", Value == true);
            b.AddAttribute(4, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, onChange));
            b.AddElementReferenceCapture(5, r => inputElement_ = r);
            b.CloseElement();
        }
    }

    // Checkboxes bind via checked/onchange, not the string-parsing path every other InputBase<T>
    // subclass goes through -- same reasoning (and same throw) as the native InputCheckbox.
    protected override bool TryParseValueFromString(string value, out bool? result, out string validationErrorMessage)
    {
        throw new NotSupportedException($"{nameof(NullableCheckboxInput)} does not parse string input. Bind to Value/Field, not CurrentValueAsString.");
    }

    private void onChange(ChangeEventArgs e) => CurrentValue = (bool?)e.Value;

    public async ValueTask DisposeAsync()
    {
        if (jsModule_ is not null)
        {
            await jsModule_.DisposeAsync();
        }
    }
}
