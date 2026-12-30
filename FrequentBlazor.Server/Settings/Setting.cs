using System.ComponentModel.DataAnnotations;

namespace FrequentBlazor.Server.Settings;

/// <summary>Any setting an app wants to keep: the key says which C# class the JSON belongs to.</summary>
public class Setting
{
    [Key, MaxLength(100)]
    public string Key { get; set; }

    public string Json { get; set; }

    public DateTime UpdatedDate { get; set; }
}
