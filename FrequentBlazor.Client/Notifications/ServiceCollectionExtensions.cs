using Microsoft.Extensions.DependencyInjection;

namespace FrequentBlazor.Client.Notifications;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="NotificationService"/> scoped (see that class for why not
    /// singleton) and <see cref="ApiService"/> against the given base address. Does not
    /// register <see cref="ConfirmDialog"/> — that's a component placed directly in a layout,
    /// not a DI service.
    /// </summary>
    public static IServiceCollection AddFrequentBlazorNotifications(this IServiceCollection services, Uri apiBaseAddress)
    {
        services.AddScoped<NotificationService>();
        services.AddHttpClient<ApiService>(client => client.BaseAddress = apiBaseAddress);

        return services;
    }
}
