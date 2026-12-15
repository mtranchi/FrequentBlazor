namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// The kind of input control an auto-generated form field should render as. Resolved once
/// per property, from its CLR type, by <see cref="FormMetadataCache"/>.
/// </summary>
public enum InputKind
{
    /// <summary>A single-line text box (any <see cref="string"/> property, short MaxLength).</summary>
    Text,

    /// <summary>A live-masked phone number box (a <see cref="string"/> property with <c>[Phone]</c>).</summary>
    Phone,

    /// <summary>A multi-line text box (a <see cref="string"/> property with a long MaxLength).</summary>
    TextArea,

    /// <summary>A what-you-see HTML editor (a <see cref="string"/> property marked <c>[RichText]</c>).</summary>
    RichText,

    /// <summary>A numeric input (int, decimal, double, float, long, short, byte, and their nullable forms).</summary>
    Number,

    /// <summary>A date input (DateOnly or DateTime, and their nullable forms).</summary>
    Date,

    /// <summary>A checkbox (bool).</summary>
    Checkbox,

    /// <summary>A dropdown populated from an enum's values.</summary>
    EnumSelect
}
