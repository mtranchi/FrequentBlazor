using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// A version of the native <see cref="InputSelect{TValue}"/> that adds a label and validation
/// message around it. The option list is generated automatically from <typeparamref name="TValue"/>'s
/// enum values whenever <c>ChildContent</c> isn't explicitly supplied — true whether driven by
/// <see cref="Field"/> (AutoForm) or used standalone with just <c>@bind-Value</c>, so a caller
/// only ever needs to hand-write <c>&lt;option&gt;</c> elements for a non-enum <c>TValue</c> or a
/// custom option order/subset.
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

        // Standalone usage (no Field) never got a ChildContent from SetParametersAsync above --
        // auto-populate it here too, so <SelectInput @bind-Value="model.SomeEnum" /> works exactly
        // like the AutoForm-driven case rather than silently rendering an empty <select>.
        if (ChildContent is null && typeof(TValue).IsEnum) ChildContent = BuildEnumOptions;

        base.OnParametersSet();
    }

    private void BuildEnumOptions(RenderTreeBuilder builder)
    {
        var sequence = 0;
        foreach (var value in Enum.GetValues(typeof(TValue)))
        {
            builder.OpenElement(sequence++, "option");
            builder.AddAttribute(sequence++, "value", value!.ToString());
            builder.AddContent(sequence++, EnumLabel.For((Enum)value));
            builder.CloseElement();
        }
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var id = FieldAccessibility.GenerateId(ValueExpression, formInstanceId_);
        var validationMessageId = $"{id}-validation";
        var isRequired = Field?.IsRequired ?? false;
        var isInvalid = FieldAccessibility.IsInvalid(AmbientEditContext, FieldIdentifier.Create(ValueExpression));
        AdditionalAttributes = FieldAccessibility.BuildInputAttributes(
            AdditionalAttributes, id, validationMessageId, isRequired, isInvalid, "form-select");

        InputRenderer.Render(builder, DisplayName, id, validationMessageId, ValueExpression, isRequired, base.BuildRenderTree);
    }
}
