using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.Versioning;
using Microsoft.Playwright;

namespace FrequentBlazor.Client.A11yTests;

/// <summary>
/// Verifies FrequentBlazor.Client.Media.ImageShrinkerFileInput actually works end to end in a real
/// browser — the JS it depends on (loading the vendored browser-image-compression, reading the
/// file, compressing it) can't be exercised by a plain xUnit test. This project started as
/// accessibility-only (see SampleFormAccessibilityTests) but the same Playwright + real-Kestrel-
/// port setup is exactly what any "needs a real browser" check needs, so it lives here too.
///
/// This supersedes an earlier attempt (ImageCompressor/CompressionPlan, since removed) that
/// routed the original file through .NET via IBrowserFile.OpenReadStream() before sending it
/// back out to JS — that version's equivalent end-to-end test hung indefinitely with zero JS
/// console output, root cause never isolated. This design avoids that entire code path: the
/// file is read directly from the &lt;input&gt; in JS and never crosses into .NET until after
/// it's already been compressed down to a few KB.
/// </summary>
[SupportedOSPlatform("windows")]
public class ImageShrinkerFileInputTests : IAsyncLifetime
{
    private KestrelWebApplicationFactory factory_ = null!;
    private IPlaywright playwright_ = null!;
    private IBrowser browser_ = null!;
    private string testImagePath_ = null!;

    public async Task InitializeAsync()
    {
        factory_ = new KestrelWebApplicationFactory();
        factory_.Start();

        playwright_ = await Playwright.CreateAsync();
        browser_ = await playwright_.Chromium.LaunchAsync();

        testImagePath_ = CreateTestImage();
    }

    public async Task DisposeAsync()
    {
        await browser_.CloseAsync();
        playwright_.Dispose();
        await factory_.DisposeAsync();
        File.Delete(testImagePath_);
    }

    [Fact]
    public async Task SelectingAFile_CompressesItToUnderTheDefaultTarget()
    {
        var page = await browser_.NewPageAsync();
        page.Console += (_, msg) => Console.WriteLine($"[browser console] {msg.Type}: {msg.Text}");
        page.PageError += (_, error) => Console.WriteLine($"[browser page error] {error}");

        // Uploads must not depend on a third party: record anything fetched from elsewhere,
        // including by the web worker.
        var outside = new List<string>();
        page.Context.Request += (_, request) =>
        {
            var url = new Uri(request.Url);
            if (url.Scheme.StartsWith("http") && url.Host != new Uri(factory_.ServerAddress).Host) outside.Add(request.Url);
        };

        await page.GotoAsync($"{factory_.ServerAddress.TrimEnd('/')}/image-compression");

        // Blazor Server needs its SignalR circuit connected before OnAfterRenderAsync has run
        // and wired the JS side up — interacting before that would silently miss the event.
        var fileInput = page.Locator("input[type='file'][data-ready]");
        await fileInput.WaitForAsync();
        await fileInput.SetInputFilesAsync(testImagePath_);

        var resultLocator = page.Locator("[data-testid='compressed-size']");
        await resultLocator.WaitForAsync(new LocatorWaitForOptions { Timeout = 30_000 });
        var compressedSizeBytes = int.Parse(await resultLocator.InnerTextAsync());

        Assert.True(compressedSizeBytes > 0);
        Assert.True(compressedSizeBytes <= 50 * 1024, $"Expected <= 50 KB (the component's default), got {compressedSizeBytes} bytes");
        Assert.DoesNotContain(outside, url => url.Contains("browser-image-compression"));
    }

    // Needs real detail (not a flat color) to meaningfully exercise compression, but pure random
    // noise is close to a worst case for JPEG — this gradient-plus-shapes image has genuine
    // detail without being adversarial to lossy compression, closer to how an actual photo
    // behaves. Uses System.Drawing.Common (Windows-only, fine for a dev-machine test run)
    // rather than SixLabors.ImageSharp to sidestep ImageSharp 4.x's build-time license key
    // requirement for a need this simple.
    private static string CreateTestImage()
    {
        const int width = 1600;
        const int height = 1200;
        var random = new Random(42);

        using var bitmap = new Bitmap(width, height, PixelFormat.Format24bppRgb);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var gradientBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
            new Rectangle(0, 0, width, height), Color.SkyBlue, Color.ForestGreen, 45f))
        {
            graphics.FillRectangle(gradientBrush, 0, 0, width, height);

            for (var i = 0; i < 40; i++)
            {
                var color = Color.FromArgb(random.Next(256), random.Next(256), random.Next(256));
                using var brush = new SolidBrush(color);
                var x = random.Next(width);
                var y = random.Next(height);
                var size = random.Next(50, 400);
                graphics.FillEllipse(brush, x, y, size, size);
            }
        }

        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        bitmap.Save(path, ImageFormat.Png);
        return path;
    }
}
