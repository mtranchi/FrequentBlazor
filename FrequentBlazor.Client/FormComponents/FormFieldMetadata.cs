using System.Reflection;

namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Everything <see cref="AutoForm"/> needs to render one field. Built once per
/// property by <see cref="FormMetadataCache"/> and cached — never rebuilt per model instance
/// or per render. <see cref="Getter"/>/<see cref="Setter"/> are compiled expression-tree
/// delegates, not raw reflection calls, so reading/writing the field at render time is a
/// normal delegate invocation, not a <c>PropertyInfo.GetValue</c>/<c>SetValue</c> call.
/// </summary>
public sealed class FormFieldMetadata
{
    /// <summary>
    /// The raw reflected property. Kept alongside the compiled <see cref="Getter"/>/<see cref="Setter"/>
    /// specifically to build a genuine `model.Property` expression tree for a custom *Input component's
    /// `ValueExpression` — Blazor's `FieldIdentifier.Create` only accepts a real member-access
    /// expression, not one built from a delegate call, so `Getter`/`Setter` can't be reused for that.
    /// </summary>
    public required PropertyInfo Property { get; init; }

    /// <summary>The CLR property name, e.g. <c>"PhoneNumber"</c>.</summary>
    public required string PropertyName { get; init; }

    /// <summary>The label shown to the user — from <c>[Display(Name = ...)]</c> if present, otherwise the property name split into words.</summary>
    public required string DisplayName { get; init; }

    /// <summary>The property's CLR type — used to pick which strongly-typed field component to mount.</summary>
    public required Type ValueType { get; init; }

    /// <summary>Which input control this field renders as.</summary>
    public required InputKind InputKind { get; init; }

    /// <summary>Whether the property has <c>[Required]</c>.</summary>
    public bool IsRequired { get; init; }

    /// <summary>The property's <c>[MaxLength]</c>, if any — only meaningful for <see cref="FrequentBlazor.Client.FormComponents.InputKind.Text"/>/<see cref="FrequentBlazor.Client.FormComponents.InputKind.TextArea"/>.</summary>
    public int? MaxLength { get; init; }

    /// <summary>Reads the current value of this property off a model instance.</summary>
    public required Func<object, object> Getter { get; init; }

    /// <summary>Writes a new value for this property onto a model instance.</summary>
    public required Action<object, object> Setter { get; init; }
}
