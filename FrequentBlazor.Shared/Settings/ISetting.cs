namespace FrequentBlazor.Shared.Settings;

/// <summary>
/// One group of settings, stored as JSON in a single row of the Setting table. Key names the row. Write it as a typed
/// out string, usually the class name, so renaming the class later does not orphan what is saved.
/// </summary>
public interface ISetting
{
    static abstract string Key { get; }
}
