using FrequentBlazor.Client.TestHarness.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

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
