using Microsoft.AspNetCore.Mvc.Testing;

namespace FrequentBlazor.Client.A11yTests;

/// <summary>
/// The standard <see cref="WebApplicationFactory{TEntryPoint}"/> boots an in-memory
/// <c>TestServer</c>, which has no real address for Playwright to navigate a browser to.
/// .NET 10 added <see cref="WebApplicationFactory{TEntryPoint}.UseKestrel(int)"/> specifically
/// for this scenario — a real Kestrel listener on a dynamically chosen port, exposed as the
/// resulting <see cref="HttpClient"/>'s <c>BaseAddress</c>.
///
/// (First attempt at this used a hand-rolled <c>CreateHost</c> override forcing Kestrel
/// manually — that threw an <c>InvalidCastException</c> at runtime trying to cast the real
/// Kestrel server to <c>TestServer</c>, since the base class's own client-creation plumbing
/// assumes a <c>TestServer</c> unless told otherwise via this API. Caught by actually running
/// the test, not just compiling it.)
/// </summary>
public class KestrelWebApplicationFactory : WebApplicationFactory<Program>
{
    private HttpClient client_ = null!;

    /// <summary>The harness's real, reachable base address.</summary>
    public string ServerAddress => client_.BaseAddress!.ToString();

    public void Start()
    {
        UseKestrel(0); // 0 = dynamically chosen free port
        client_ = CreateClient();
    }
}
