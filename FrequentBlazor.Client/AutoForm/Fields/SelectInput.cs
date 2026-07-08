using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace FrequentBlazor.Client.AutoForm.Fields;

/// <summary>
/// A version of the native <see cref="InputSelect{TValue}"/> that adds a label and validation
/// message around it. When <see cref="Field"/> is set (by AutoFormComponent, for an enum
/// property), the option list is generated automatically from the enum's values via
/// <c>ChildContent</c> — the same parameter a developer would otherwise populate by hand with
/// their own <c>&lt;option&gt;</c> elements when using this standalone.
/// </summary>
public class SelectInput<TValue> : InputSelect<TValue>
{
    /// <summary>When set, drives Value/ValueChanged/ValueExpression/ChildContent from this field's metadata (TValue must be an enum).</summary>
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
            Value = (TValue)field.Getter(model);
            ValueChanged = EventCallback.Factory.Create<TValue>(this, v => field.Setter(model, v));
            ValueExpression = PropertyAccessor.BuildValueExpression<TValue>(field.Property, model);
            ChildContent = BuildEnumOptions;
        }

        return base.SetParametersAsync(parameters);
    }

    protected override void OnParametersSet()
    {
        if (Field is not null && string.IsNullOrEmpty(DisplayName)) DisplayName = Field.DisplayName;

        base.OnParametersSet();
    }

    private void BuildEnumOptions(RenderTreeBuilder builder)
    {
        var sequence = 0;
        foreach (var value in Enum.GetValues(typeof(TValue)))
        {
            builder.OpenElement(sequence++, "option");
            builder.AddAttribute(sequence++, "value", value!.ToString());
            builder.AddContent(sequence++, value.ToString());
            builder.CloseElement();
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var id = FieldAccessibility.GenerateId(ValueExpression, formInstanceId_);
        var validationMessageId = $"{id}-validation";
        var isInvalid = FieldAccessibility.IsInvalid(AmbientEditContext, FieldIdentifier.Create(ValueExpression));
        AdditionalAttributes = FieldAccessibility.BuildInputAttributes(
            AdditionalAttributes, id, validationMessageId, Field?.IsRequired ?? false, isInvalid);

        InputRenderer.Render(builder, DisplayName, id, validationMessageId, ValueExpression, base.BuildRenderTree);
    }
}
