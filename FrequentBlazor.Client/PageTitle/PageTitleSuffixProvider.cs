namespace FrequentBlazor.Client.PageTitle;

// Registered once per app -- e.g. builder.Services.AddSingleton(new PageTitleSuffixProvider("- Acme LLC"))
// -- so every page's <PageTitleWithSuffix> picks up the app's suffix automatically, without
// repeating the literal string at every call site. An app that never registers this just gets no
// suffix appended (PageTitleWithSuffix resolves it via a nullable DI lookup, not @inject, for
// exactly this reason).
public class PageTitleSuffixProvider(string suffix)
{
    public string Suffix { get; } = suffix;
}
