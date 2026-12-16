using FrequentBlazor.Client.FormComponents.Fields;

namespace FrequentBlazor.Client.Tests;

public class PhoneNumberMaskTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("5", "(5")]
    [InlineData("555", "(555")]
    [InlineData("5551", "(555) 1")]
    [InlineData("555123", "(555) 123")]
    [InlineData("5551234", "(555) 123-4")]
    [InlineData("5551234567", "(555) 123-4567")]
    public void Format_ProgressivelyMasksDomesticDigitsByDefault(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNumberMask.Format(raw));
    }

    [Fact]
    public void Format_TruncatesDomesticInputBeyondTenDigits()
    {
        Assert.Equal("(555) 123-4567", PhoneNumberMask.Format("55512345678"));
    }

    [Fact]
    public void Format_StripsNonDigitPunctuationFromDomesticInput()
    {
        Assert.Equal("(555) 123-4567", PhoneNumberMask.Format("(555) 123-4567"));
    }

    [Theory]
    [InlineData("+", "+")]
    [InlineData("+4", "+4")]
    [InlineData("+44", "+44")]
    [InlineData("+447", "+447")]
    [InlineData("+4478", "+447 8")]
    [InlineData("+44789123456", "+447 891 234 56")]
    public void Format_SwitchesToInternationalGroupingWhenInputStartsWithPlus(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNumberMask.Format(raw));
    }

    [Theory]
    [InlineData("+1", "+1")]
    [InlineData("+15", "(5")]
    [InlineData("+1 555 123 4567", "(555) 123-4567")]
    [InlineData("+1 (555) 123-4567", "(555) 123-4567")]
    [InlineData("+15551234567", "(555) 123-4567")]
    [InlineData("1 555 123 4567", "(555) 123-4567")]
    [InlineData("15551234567", "(555) 123-4567")]
    [InlineData("1-555-123-4567", "(555) 123-4567")]
    public void Format_DropsTheUsCountryCodeFromAPastedNumber(string raw, string expected)
    {
        Assert.Equal(expected, PhoneNumberMask.Format(raw));
    }

    [Fact]
    public void Format_KeepsOtherCountryCodesInternational()
    {
        Assert.Equal("+447 891 234 567", PhoneNumberMask.Format("+44 7891 234 567"));
    }

    [Fact]
    public void Format_TruncatesInternationalInputBeyondFifteenDigits()
    {
        var result = PhoneNumberMask.Format("+4412345678901234567");

        Assert.Equal("+441 234 567 890 123", result);
    }

    [Fact]
    public void Format_ReturnsEmptyForNullOrEmptyInput()
    {
        Assert.Equal(string.Empty, PhoneNumberMask.Format(string.Empty));
    }

    [Theory]
    [InlineData("5551234567", "(555) 123-4567")]
    [InlineData("15551234567", "(555) 123-4567")]
    [InlineData("+1 555 123 4567", "(555) 123-4567")]
    [InlineData("(555) 123-4567", "(555) 123-4567")]
    [InlineData("+447891234567", "+447 891 234 567")]
    [InlineData("555-1234", "555-1234")]
    [InlineData("555123456789", "555123456789")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void FormatForDisplay_FormatsKnownShapesAndLeavesTheRestAlone(string stored, string expected)
    {
        Assert.Equal(expected, PhoneNumberMask.FormatForDisplay(stored));
    }

    [Theory]
    [InlineData("(555) 123-4567", "5551234567")]
    [InlineData("+44 789 123", "+44789123")]
    [InlineData(null, "")]
    public void ToDialable_KeepsOnlyDigitsAndALeadingPlus(string stored, string expected)
    {
        Assert.Equal(expected, PhoneNumberMask.ToDialable(stored));
    }
}
