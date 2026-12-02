using StarportAlliance.StarCrewLauncher.Shared.Models;

namespace StarportAlliance.StarCrewLauncher.Shared.Abstractions;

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
