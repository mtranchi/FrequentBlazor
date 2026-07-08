namespace FrequentBlazor.Client.Notifications;

/// <summary>Severity of a toast shown via <see cref="NotificationService"/>, controlling its color.</summary>
public enum NoticeLevel
{
    Info,
    Success,
    Warning,
    Error
}

/// <summary>One toast notification. Plain text only by design — see <see cref="NotificationDisplay"/> for why.</summary>
public sealed class Notice
{
    public required string Message { get; init; }
    public NoticeLevel Level { get; init; } = NoticeLevel.Info;
    public TimeSpan Duration { get; init; } = TimeSpan.FromSeconds(5);
}
