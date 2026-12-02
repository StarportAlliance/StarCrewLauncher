namespace StarportAlliance.StarCrewLauncher.Shared.Models;

internal sealed record NotificationMessage(
    string Title,
    string? Message,
    NotificationSeverity Severity,
    NotificationAction? Action = null
);

internal sealed record NotificationAction(string Label, Action Callback);
