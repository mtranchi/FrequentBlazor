namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Marks a <see cref="string"/> property to be edited with the what-you-see rich-text editor
/// (<see cref="Fields.RichTextInput"/>) instead of a plain text box when <see cref="AutoForm"/> or
/// <see cref="FormFieldsGenerator"/> builds the form. The property holds HTML, so the server that
/// stores it must sanitize it (FrequentBlazor.Server's HtmlSanitizerService) before saving.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class RichTextAttribute : Attribute
{
}
