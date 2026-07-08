using Ganss.Xss;

namespace FrequentBlazor.Server.Services;

public class HtmlSanitizerService
{
    private HtmlSanitizer sanitizer = null!;

    public string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return string.Empty;
        }

        sanitizer ??= new HtmlSanitizer();

        return sanitizer.Sanitize(html);
    }
}
