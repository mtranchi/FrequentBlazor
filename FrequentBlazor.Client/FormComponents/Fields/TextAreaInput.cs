using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// A version of the native <see cref="InputTextArea"/> that adds a label and validation
/// message around it — the multi-line counterpart to <see cref="TextInput"/>, mounted
/// for string properties whose <c>[MaxLength]</c> is long enough to warrant a text area.
/// </summary>
public class TextAreaInput : InputTextArea
{
    /// <summary>When set, drives Value/ValueChanged/ValueExpression from this field's metadata.</summary>
    [Parameter]
    public FormFieldMetadata Field { get; set; } = null!;

    /// <summary>The model instance <see cref="Field"/> reads/writes, when Field is set.</summary>
    [Parameter]
    public object Model { get; set; } = null!;

    // DisplayName is NOT redeclared here -- see TextInput for why (InputBase<T> already declares
    // it as a real [Parameter] used by the framework's own validation-message formatting).

    [CascadingParameter]
    private EditContext AmbientEditContext { get; set; } = null!;

    private readonly Guid formInstanceId_ = Guid.NewGuid();

    // See TextInput for why this has to happen here, before base.SetParametersAsync,
    // rather than in OnParametersSet.
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (parameters.TryGetValue<FormFieldMetadata>(nameof(Field), out var field) && field is not null)
        {
            var model = parameters.GetValueOrDefault<object>(nameof(Model));
            Value = (string)field.Getter(model);
            ValueChanged = EventCallback.Factory.Create<string>(this, v => field.Setter(model, v));
            ValueExpression = PropertyAccessor.BuildValueExpression<string>(field.Property, model);
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        if (Field is not null && string.IsNullOrEmpty(DisplayName)) DisplayName = Field.DisplayName;

        base.OnParametersSet();
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var id = FieldAccessibility.GenerateId(ValueExpression, formInstanceId_);
        var validationMessageId = $"{id}-validation";
        var isRequired = Field?.IsRequired ?? false;
        var isInvalid = FieldAccessibility.IsInvalid(AmbientEditContext, FieldIdentifier.Create(ValueExpression));
        AdditionalAttributes = FieldAccessibility.BuildInputAttributes(
            AdditionalAttributes, id, validationMessageId, isRequired, isInvalid, "form-control");

        InputRenderer.Render(builder, DisplayName, id, validationMessageId, ValueExpression, isRequired, base.BuildRenderTree);
    }
}
