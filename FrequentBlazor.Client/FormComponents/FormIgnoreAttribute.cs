namespace FrequentBlazor.Client.FormComponents;

/// <summary>
/// Excludes a public property from auto-generated forms — e.g. a UI-only flag that has its
/// own dedicated control elsewhere on the page, rather than belonging in the generated field
/// list. Properties marked <c>[NotMapped]</c> don't need this too; <see cref="FormMetadataCache"/>
/// already skips those.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FormIgnoreAttribute : Attribute;
