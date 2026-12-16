namespace FrequentBlazor.Client.FormComponents.Fields;

/// <summary>
/// Live phone-number formatting for <see cref="PhoneInput"/>. Defaults to a standard US
/// 10-digit mask, progressively filled in as digits are typed; switches to a loose
/// international grouping the moment the raw input starts with "+". Deliberately not a full
/// per-country mask (that needs a real phone-number library like libphonenumber) -- this is a
/// lightweight default good enough for a small app's own data entry, not a validation guarantee.
/// </summary>
public static class PhoneNumberMask
{
    private const int DomesticDigitCount = 10;
    private const int InternationalMaxDigits = 15; // ITU E.164's own cap, country code included.

    public static string Format(string raw)
    {
        if (string.IsNullOrEmpty(raw)) return string.Empty;

        var isInternational = raw.TrimStart().StartsWith('+');
        var digits = new string(raw.Where(char.IsDigit).ToArray());

        // A pasted "+1 555 123 4567" or "1 555 123 4567" is a US/Canada number with its country code: show it
        // the domestic way. A lone "+1" stays as typed until a second digit shows which way it is going.
        if (isInternational && digits.Length >= 2 && digits[0] == '1') return formatDomestic(truncate(digits[1..], DomesticDigitCount));
        if (!isInternational && digits.Length > DomesticDigitCount && digits[0] == '1') digits = digits[1..];

        return isInternational
            ? formatInternational(truncate(digits, InternationalMaxDigits))
            : formatDomestic(truncate(digits, DomesticDigitCount));
    }

    /// <summary>
    /// Formats an already-stored phone number for read-only display: 10 digits (or 11 with a
    /// leading US/Canada "1") become "(###) ###-####", a leading "+" gets the loose international
    /// grouping, and anything else (extensions, partial or unusual numbers) is returned as stored
    /// rather than mangled.
    /// </summary>
    public static string FormatForDisplay(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return string.Empty;

        var trimmed = stored.Trim();
        if (trimmed.StartsWith('+')) return Format(trimmed);

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());
        if (digits.Length == DomesticDigitCount + 1 && digits[0] == '1') digits = digits[1..];

        return digits.Length == DomesticDigitCount ? formatDomestic(digits) : trimmed;
    }

    /// <summary>The digits (with a leading "+" if one was stored) a tel: link needs.</summary>
    public static string ToDialable(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return string.Empty;

        var digits = new string(stored.Where(char.IsDigit).ToArray());
        return stored.TrimStart().StartsWith('+') ? "+" + digits : digits;
    }

    // Matches the "(###) ###-####" convention already used throughout this app's own
    // server-side PhoneNumber formatting (e.g. LandlordApp's TenantApplication.PhoneNumber
    // getter) -- progressively filled in as digits are typed rather than only once all 10 exist.
    private static string formatDomestic(string digits) => digits.Length switch
    {
        0 => string.Empty,
        <= 3 => $"({digits}",
        <= 6 => $"({digits[..3]}) {digits[3..]}",
        _ => $"({digits[..3]}) {digits[3..6]}-{digits[6..]}",
    };

    // No per-country grouping rules (that's a real phone-number library's job) -- just chunks of
    // 3 after the "+", which reads reasonably for most countries without claiming accuracy it
    // can't back up.
    private static string formatInternational(string digits)
    {
        if (digits.Length == 0) return "+";

        var groups = new List<string>();
        for (var i = 0; i < digits.Length; i += 3)
        {
            groups.Add(digits.Substring(i, Math.Min(3, digits.Length - i)));
        }

        return "+" + string.Join(' ', groups);
    }

    private static string truncate(string digits, int max) => digits.Length > max ? digits[..max] : digits;
}
