using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// A version of the native <see cref="InputText"/> that adds a label and validation message
/// around it. Genuinely inherits from <see cref="InputText"/> — <c>Value</c>, <c>ValueChanged</c>,
/// <c>ValueExpression</c>, and <c>AdditionalAttributes</c> are the same inherited parameters,
/// not redeclared, so <c>&lt;TextInput @bind-Value="model.Name" /&gt;</c> works exactly
/// like the native component would. <see cref="Field"/>/<see cref="Model"/> are an additional,
/// optional pair AutoForm sets to drive those same inherited parameters reflectively —
/// set either Value directly, or Field+Model, not both.
/// </summary>
public class TextInput : InputText
{
    /// <summary>When set, drives Value/ValueChanged/ValueExpression from this field's metadata.</summary>
    [Parameter]
    public FormFieldMetadata Field { get; set; } = null!;

    /// <summary>The model instance <see cref="Field"/> reads/writes, when Field is set.</summary>
    [Parameter]
    public object Model { get; set; } = null!;

    // DisplayName is NOT redeclared here -- InputBase<T> already declares it as a real [Parameter]
    // (see learn.microsoft.com/aspnet/core/blazor/forms/input-components, "Display name support"),
    // used by the framework's own validation-message formatting. Redeclaring it would just shadow
    // the base member (silently wrong: the framework's internal InputBase<T>-typed code paths
    // would keep seeing the base value, not ours) instead of genuinely participating in it.

    [CascadingParameter]
    private EditContext AmbientEditContext { get; set; } = null!;

    private readonly Guid formInstanceId_ = Guid.NewGuid();

    // InputBase<T>.SetParametersAsync checks that ValueExpression is set BEFORE
    // OnParametersSet ever runs — computing it there is too late, InputBase throws first.
    // This has to happen here, before calling base.SetParametersAsync.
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
