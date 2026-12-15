using System.ComponentModel.DataAnnotations;
using FrequentBlazor.Client.FormComponents;

namespace FrequentBlazor.Client.TestHarness;

public enum SampleChoice
{
    OptionOne,
    OptionTwo,
    OptionThree
}

/// <summary>
/// One property per InputKind AutoForm supports, so the accessibility test exercises every
/// generated field kind against a single rendered form rather than needing a page per kind.
/// </summary>
public class SampleFormModel
{
    [Required, MaxLength(64)]
    public string ShortText { get; set; } = string.Empty;

    [MaxLength(2000)]
    public string LongText { get; set; } = string.Empty;

    [RichText, MaxLength(4000)]
    public string RichNotes { get; set; } = string.Empty;

    public int Number { get; set; }

    public DateOnly Date { get; set; }

    public bool IsChecked { get; set; }

    public SampleChoice Choice { get; set; }
}
