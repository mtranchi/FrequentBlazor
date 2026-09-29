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

    [Fact]
    public void Format_TruncatesInternationalInputBeyondFifteenDigits()
    {
        var result = PhoneNumberMask.Format("+1234567890123456789");

        Assert.Equal("+123 456 789 012 345", result);
    }

    [Fact]
    public void Format_ReturnsEmptyForNullOrEmptyInput()
    {
        Assert.Equal(string.Empty, PhoneNumberMask.Format(string.Empty));
    }
}
