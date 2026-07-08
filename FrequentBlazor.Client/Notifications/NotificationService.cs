namespace FrequentBlazor.Client.Notifications;

/// <summary>
/// Queues toast notifications for <see cref="NotificationDisplay"/> to render. Registered
/// scoped, not singleton — singleton would leak one user's notices into every other user's
/// browser if this package is ever used from a Blazor Server app (scoped and singleton behave
/// identically in Blazor WebAssembly, so this costs nothing there).
/// </summary>
public sealed class NotificationService
{
    private readonly List<Notice> notices_ = [];

    /// <summary>Raised whenever the notice list changes, so <see cref="NotificationDisplay"/> knows to re-render.</summary>
    public event Action NoticesChanged;

    /// <summary>The currently active notices.</summary>
    public IReadOnlyList<Notice> Notices => notices_;

    /// <summary>Shows a toast, auto-dismissed after <see cref="Notice.Duration"/>.</summary>
    public void Show(string message, NoticeLevel level = NoticeLevel.Info)
    {
        var notice = new Notice { Message = message, Level = level };
        notices_.Add(notice);
        NoticesChanged?.Invoke();
        _ = RemoveAfterDelayAsync(notice);
    }

    /// <summary>Shorthand for <see cref="Show"/> at <see cref="NoticeLevel.Error"/>.</summary>
    public void ShowError(string message) => Show(message, NoticeLevel.Error);

    /// <summary>
    /// Shows an error toast built from a failed HTTP response's body, if any — the "turn a
    /// failed API call directly into a readable error" idiom worth keeping from the prior
    /// project. Does nothing if the response was successful.
    /// </summary>
    public async Task NotifyIfUnsuccessfulAsync(HttpResponseMessage response, string defaultMessage = "Something went wrong.")
    {
        if (response.IsSuccessStatusCode) return;

        var body = await response.Content.ReadAsStringAsync();
        ShowError(string.IsNullOrWhiteSpace(body) ? defaultMessage : body);
    }

    private async Task RemoveAfterDelayAsync(Notice notice)
    {
        await Task.Delay(notice.Duration);
        notices_.Remove(notice);
        NoticesChanged?.Invoke();
    }
}
