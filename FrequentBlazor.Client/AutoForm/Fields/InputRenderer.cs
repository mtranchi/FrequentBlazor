using System.Linq.Expressions;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace FrequentBlazor.Client.AutoForm.Fields;

/// <summary>
/// The shared "label above, native input, validation message below" layout every custom *Input component
/// input renders. Pulled out so each *Input component's <c>BuildRenderTree</c> override is a
/// one-liner instead of duplicating this markup five times. Wires up the accessibility
/// association explicitly rather than leaving it to chance — the `label` is linked to the
/// input via `for`/`id` (not just visual proximity), and the input points at its validation
/// message via `aria-describedby` (both ids computed by <see cref="FieldAccessibility"/>).
/// </summary>
internal static class InputRenderer
{
    /// <summary>
    /// Renders the label/input/validation-message wrapper. <paramref name="renderBaseInput"/>
    /// is the base native component's own <c>BuildRenderTree</c> (e.g. <c>base.BuildRenderTree</c>),
    /// so the actual <c>&lt;input&gt;</c> markup is still the framework's, not reimplemented here.
    /// </summary>
    public static void Render<TValue>(
        RenderTreeBuilder builder,
        string label,
        string inputId,
        string validationMessageId,
        Expression<Func<TValue>> valueExpression,
        Action<RenderTreeBuilder> renderBaseInput)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "mb-3");

        if (!string.IsNullOrEmpty(label))
        {
            builder.OpenElement(2, "label");
            builder.AddAttribute(3, "class", "form-label");
            builder.AddAttribute(4, "for", inputId);
            builder.AddContent(5, label);
            builder.CloseElement();
        }

        renderBaseInput(builder);

        builder.OpenComponent<ValidationMessage<TValue>>(6);
        builder.AddComponentParameter(7, nameof(ValidationMessage<TValue>.For), valueExpression);
        builder.AddComponentParameter(8, "AdditionalAttributes",
            new Dictionary<string, object> { ["id"] = validationMessageId, ["role"] = "alert" });
        builder.CloseComponent();

        builder.CloseElement();
    }

    /// <summary>
    /// The checkbox-specific layout — checkbox first, label after, both inside a Bootstrap
    /// <c>form-check</c> wrapper, which reads better than label-above-checkbox.
    /// </summary>
    public static void RenderCheckbox(
        RenderTreeBuilder builder,
        string label,
        string inputId,
        string validationMessageId,
        Expression<Func<bool>> valueExpression,
        Action<RenderTreeBuilder> renderBaseInput)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "mb-3 form-check");

        renderBaseInput(builder);

        if (!string.IsNullOrEmpty(label))
        {
            builder.OpenElement(2, "label");
            builder.AddAttribute(3, "class", "form-check-label");
            builder.AddAttribute(4, "for", inputId);
            builder.AddContent(5, label);
            builder.CloseElement();
        }

        builder.OpenComponent<ValidationMessage<bool>>(6);
        builder.AddComponentParameter(7, nameof(ValidationMessage<bool>.For), valueExpression);
        builder.AddComponentParameter(8, "AdditionalAttributes",
            new Dictionary<string, object> { ["id"] = validationMessageId, ["role"] = "alert" });
        builder.CloseComponent();

        builder.CloseElement();
    }
}
