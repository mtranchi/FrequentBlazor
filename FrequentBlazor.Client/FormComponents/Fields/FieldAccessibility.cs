using System.Linq.Expressions;
using Microsoft.AspNetCore.Components.Forms;

namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// The `id`/`for`/`aria-*` wiring shared by every custom *Input component, pulled out so it's written
/// once instead of five times. Works whether a field is AutoForm-driven (via `Field`/`Model`)
/// or used standalone (a plain `@bind-Value`), since it derives the field name from
/// <c>ValueExpression</c> either way rather than depending on `Field` being set.
/// </summary>
internal static class FieldAccessibility
{
    /// <summary>A stable id for this field, unique per rendered form instance.</summary>
    public static string GenerateId(LambdaExpression valueExpression, Guid formInstanceId) =>
        $"{ExtractMemberName(valueExpression)}-{formInstanceId:N}";

    /// <summary>
    /// Merges `id`/`aria-describedby`/`aria-required`/`aria-invalid`/`class` on top of whatever
    /// `AdditionalAttributes` the consumer's markup already produced this render. Safe to call
    /// every render (not just once) — Blazor re-derives the catch-all `AdditionalAttributes`
    /// dictionary fresh from the consumer's markup each parameter-set cycle, so there's no
    /// stale value from a prior render still sitting in `existing` to worry about. `aria-invalid`
    /// specifically needs to be recomputed every render since validation state changes without
    /// necessarily changing any of this component's own parameters.
    /// </summary>
    /// <param name="baseClass">
    /// The Bootstrap class this field type always needs (e.g. "form-control", "form-select") --
    /// applied unconditionally, not left for every call site to remember to pass. Merged ahead
    /// of, not instead of, any caller-supplied `class` in `existing` (e.g. a layout utility class
    /// like "mb-2" on one specific field) -- AutoForm-generated fields pass no explicit class at
    /// all, so without this they'd render completely unstyled.
    /// </param>
    public static IReadOnlyDictionary<string, object> BuildInputAttributes(
        IReadOnlyDictionary<string, object> existing, string id, string validationMessageId, bool isRequired, bool isInvalid,
        string baseClass)
    {
        var attributes = existing is null
            ? new Dictionary<string, object>()
            : new Dictionary<string, object>(existing);

        attributes["id"] = id;
        attributes["aria-describedby"] = validationMessageId;
        attributes["aria-invalid"] = isInvalid ? "true" : "false";
        if (isRequired) attributes["aria-required"] = "true";

        attributes["class"] = attributes.TryGetValue("class", out var existingClass) && !string.IsNullOrWhiteSpace(existingClass as string)
            ? $"{baseClass} {existingClass}"
            : baseClass;

        return attributes;
    }

    /// <summary>Whether this field currently has a validation error, for `aria-invalid`.</summary>
    public static bool IsInvalid(EditContext editContext, FieldIdentifier fieldIdentifier) =>
        editContext is not null && editContext.GetValidationMessages(fieldIdentifier).Any();

    private static string ExtractMemberName(LambdaExpression expression) =>
        expression.Body is MemberExpression member ? member.Member.Name : "field";
}
