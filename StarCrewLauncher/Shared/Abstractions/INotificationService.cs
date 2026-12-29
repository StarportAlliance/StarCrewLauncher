using StarCrewLauncher.Shared.Models;

namespace StarCrewLauncher.Shared.Abstractions;

internal interface INotificationService
{
    event EventHandler<NotificationMessage>? Requested;

    void Notify(
        string title,
        string? message,
        NotificationSeverity severity,
        NotificationAction? action = null
    );
}
