using Deque.AxeCore.Playwright;
using Microsoft.Playwright;

namespace FrequentBlazor.Client.A11yTests;

/// <summary>
/// Renders AutoForm's sample page (one field per InputKind — see
/// FrequentBlazor.Client.TestHarness.SampleFormModel) in a real Chromium instance via Playwright and
/// scans it with axe-core. This is what actually verifies the accessibility work in
/// packages/dotnet/blazor_ui — a real, tool-verified check, not a self-review.
///
/// Requires Playwright's browser binaries to be installed once per machine — run the
/// generated `playwright.ps1 install` script from this project's build output before running
/// this test the first time; it isn't run automatically as part of the test itself.
/// </summary>
public class SampleFormAccessibilityTests : IAsyncLifetime
{
    private KestrelWebApplicationFactory factory_ = null!;
    private IPlaywright playwright_ = null!;
    private IBrowser browser_ = null!;

    public async Task InitializeAsync()
    {
        factory_ = new KestrelWebApplicationFactory();
        factory_.Start();

        playwright_ = await Playwright.CreateAsync();
        browser_ = await playwright_.Chromium.LaunchAsync();
    }

    public async Task DisposeAsync()
    {
        await browser_.CloseAsync();
        playwright_.Dispose();
        await factory_.DisposeAsync();
    }

    [Fact]
    public async Task SampleForm_HasNoAxeViolations()
    {
        var page = await browser_.NewPageAsync();
        var browserProblems = new List<string>();
        page.Console += (_, m) => { if (m.Type == "error") browserProblems.Add(m.Text); };
        page.PageError += (_, e) => browserProblems.Add(e);
        var response = await page.GotoAsync($"{factory_.ServerAddress.TrimEnd('/')}/sample-form");
        Assert.NotNull(response);
        Assert.True(response.Ok, $"Navigation failed: {response.Status} {response.StatusText}. Address was {factory_.ServerAddress}");

        // Blazor Server needs its SignalR circuit connected before the interactive form is
        // fully live — wait for a real rendered field rather than an arbitrary delay. A plain
        // "input" selector also matches the antiforgery hidden input, which never becomes
        // visible, so it has to be scoped to an actual visible field.
        await page.WaitForSelectorAsync("input[name='ShortText']");

        // The rich-text editor adds Quill to the page on demand, so wait for its toolbar before scanning.
        try
        {
            await page.WaitForSelectorAsync(".rte .ql-toolbar");
        }
        catch (TimeoutException)
        {
            throw new Xunit.Sdk.XunitException("The rich-text editor never appeared. Browser errors: " + string.Join(" | ", browserProblems));
        }

        var results = await page.RunAxe();

        Assert.Empty(results.Violations);
    }
}
