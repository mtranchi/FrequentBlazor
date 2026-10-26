using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FrequentBlazor.Client.Diagnostics;

public static class ClientErrorLoggingExtensions
{
    /// <summary>
    /// Posts every Error/Critical log (which includes Blazor's own unhandled-exception logging) to
    /// the host's client-error endpoint, using the app's default HttpClient. Fire-and-forget; a
    /// failed post is dropped, never logged (logging it would loop).
    /// </summary>
    public static IServiceCollection AddClientErrorLogging(this IServiceCollection services_, string endpoint_ = "client-errors")
    {
        services_.AddSingleton<ILoggerProvider>(sp => new ClientErrorLoggerProvider(() => sp.GetRequiredService<HttpClient>(), endpoint_));
        return services_;
    }
}

internal sealed class ClientErrorLoggerProvider(Func<HttpClient> httpClientFactory_, string endpoint_) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName_) => new ClientErrorLogger(this, categoryName_);

    public void Dispose() { }

    private const int MaxReportsPerSession = 25;
    private int sent;

    internal void Report(string category_, string message_, Exception exception_)
    {
        // HTTP-stack categories: a failed post of an error would otherwise log an error and loop.
        if (category_.StartsWith("System.Net.Http") || category_.StartsWith("Microsoft.Extensions.Http")) return;
        if (Interlocked.Increment(ref sent) > MaxReportsPerSession) return;

        _ = postAsync(category_, message_, exception_);
    }

    private async Task postAsync(string category_, string message_, Exception exception_)
    {
        try
        {
            var http = httpClientFactory_();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await http.PostAsJsonAsync(endpoint_, new
            {
                message = $"{category_}: {message_}",
                stackTrace = exception_?.ToString(),
                platform = "blazor-wasm",
                appVersion = "",
                route = http.BaseAddress?.ToString() ?? "",
            }, cts.Token);
        }
        catch
        {
            // Reporting a failure must never become a failure.
        }
    }
}

internal sealed class ClientErrorLogger(ClientErrorLoggerProvider provider_, string category_) : ILogger
{
    public IDisposable BeginScope<TState>(TState state_) where TState : notnull => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel_) => logLevel_ >= LogLevel.Error;

    public void Log<TState>(LogLevel logLevel_, EventId eventId_, TState state_, Exception exception_, Func<TState, Exception, string> formatter_)
    {
        if (!IsEnabled(logLevel_)) return;
        provider_.Report(category_, formatter_(state_, exception_), exception_);
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
