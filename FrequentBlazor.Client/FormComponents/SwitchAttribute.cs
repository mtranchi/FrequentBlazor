namespace FrequentBlazor.Client.FormComponents;

/// <summary>Marks a <see cref="bool"/> property to be drawn as an on/off switch instead of a checkbox.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SwitchAttribute : Attribute
{
}
