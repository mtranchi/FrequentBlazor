using System.Net.Http.Json;

namespace FrequentBlazor.Client.Notifications;

/// <summary>
/// A typed HTTP wrapper that automatically shows/hides a busy indicator (see
/// <see cref="Spinner"/>) around each call and turns a failed response directly into a
/// notification via <see cref="NotificationService"/>, so calling code doesn't have to
/// repeat that error-handling boilerplate at every call site.
/// </summary>
public sealed class ApiService(HttpClient httpClient, NotificationService notifications)
{
    /// <summary>Raised when <see cref="IsBusy"/> changes, so <see cref="Spinner"/> knows to re-render.</summary>
    public event Action BusyStateChanged;

    /// <summary>Whether a request is currently in flight.</summary>
    public bool IsBusy { get; private set; }

    /// <summary>GETs and deserializes JSON, or returns default and shows a notification on failure.</summary>
    public async Task<T> GetAsync<T>(string url)
    {
        var response = await SendAsync(() => httpClient.GetAsync(url));
        if (!response.IsSuccessStatusCode)
        {
            await notifications.NotifyIfUnsuccessfulAsync(response);
            return default;
        }

        return await response.Content.ReadFromJsonAsync<T>();
    }

    /// <summary>POSTs a JSON payload, returning whether it succeeded. Shows a notification on failure.</summary>
    public async Task<bool> PostAsync<T>(string url, T payload)
    {
        var response = await SendAsync(() => httpClient.PostAsJsonAsync(url, payload));
        return await HandleResultAsync(response);
    }

    /// <summary>PUTs a JSON payload, returning whether it succeeded. Shows a notification on failure.</summary>
    public async Task<bool> PutAsync<T>(string url, T payload)
    {
        var response = await SendAsync(() => httpClient.PutAsJsonAsync(url, payload));
        return await HandleResultAsync(response);
    }

    /// <summary>DELETEs a resource, returning whether it succeeded. Shows a notification on failure.</summary>
    public async Task<bool> DeleteAsync(string url)
    {
        var response = await SendAsync(() => httpClient.DeleteAsync(url));
        return await HandleResultAsync(response);
    }

    private async Task<bool> HandleResultAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode) return true;

        await notifications.NotifyIfUnsuccessfulAsync(response);
        return false;
    }

    private async Task<HttpResponseMessage> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        SetBusy(true);
        try
        {
            return await send();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        IsBusy = busy;
        BusyStateChanged?.Invoke();
    }
}
