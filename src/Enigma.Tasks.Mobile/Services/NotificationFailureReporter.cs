using System;
using Avalonia.Threading;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IFailureReporter"/>: the snackbar.
/// </summary>
public sealed class NotificationFailureReporter : IFailureReporter
{
    private readonly INotificationService _notifications;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="notifications">Shows the message.</param>
    public NotificationFailureReporter(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        _notifications = notifications;
    }

    /// <inheritdoc />
    public void Report(string message) => Dispatcher.UIThread.Post(() => _notifications.Show(message));
}
