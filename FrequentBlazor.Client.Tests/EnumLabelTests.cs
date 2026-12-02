using System.ComponentModel.DataAnnotations;
using FrequentBlazor.Client.FormComponents;

namespace FrequentBlazor.Client.Tests;

public class EnumLabelTests
{
    public enum Sample
    {
        PropertyManager,
        CashApp,
        ACH,
        Cash,
        [Display(Name = "Wire transfer (bank)")]
        Wire,
        Level2Cache
    }

    [Theory]
    [InlineData(Sample.PropertyManager, "Property Manager")]
    [InlineData(Sample.CashApp, "Cash App")]
    [InlineData(Sample.ACH, "ACH")]
    [InlineData(Sample.Cash, "Cash")]
    [InlineData(Sample.Wire, "Wire transfer (bank)")]
    [InlineData(Sample.Level2Cache, "Level2 Cache")]
    public void For_SplitsPascalCaseAndHonorsDisplayName(Sample value_, string expected_)
    {
        Assert.Equal(expected_, EnumLabel.For(value_));
    }
}
