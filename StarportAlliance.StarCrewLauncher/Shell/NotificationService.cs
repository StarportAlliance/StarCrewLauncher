using StarportAlliance.StarCrewLauncher.Shared.Abstractions;
using StarportAlliance.StarCrewLauncher.Shared.Models;

namespace StarportAlliance.StarCrewLauncher.Shell;

internal sealed class NotificationService : INotificationService
{
    public event EventHandler<NotificationMessage>? Requested;

    public void Notify(
        string title,
        string? message,
        NotificationSeverity severity,
        NotificationAction? action = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        Requested?.Invoke(this, new NotificationMessage(title, message, severity, action));
    }
}
