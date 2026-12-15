using FrequentBlazor.Client.TestHarness.Components;

var builder = WebApplication.CreateBuilder(args);

// ImageShrinkerFileInput hands its result back in one interop message, over SignalR's 32 KB
// default under Server rendering (WebAssembly, which the apps use, has no such limit).
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents()
    .AddHubOptions(options => options.MaximumReceiveMessageSize = 1024 * 1024);

var app = builder.Build();

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

// No HTTPS redirect here — this project only exists to give the accessibility test suite
// something real to point Playwright at, plain HTTP keeps that setup simple.
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();

// Exposed so the test project can boot this app in-process via WebApplicationFactory<Program>.
public partial class Program;
