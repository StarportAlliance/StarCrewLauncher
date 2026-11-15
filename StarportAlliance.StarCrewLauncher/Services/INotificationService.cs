using StarportAlliance.StarCrewLauncher.Models;

namespace StarportAlliance.StarCrewLauncher.Services;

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
