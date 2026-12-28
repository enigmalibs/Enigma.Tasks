using System;
using System.Globalization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Says what an edit did in the snackbar, where a deletion comes with the button that undoes it.
/// </summary>
public sealed class NotificationEditorMessages : IEditorMessages
{
    private readonly INotificationService _notifications;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="notifications">Where it is said.</param>
    public NotificationEditorMessages(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        _notifications = notifications;
    }

    /// <inheritdoc />
    public void ShowDeleted(ListRemoval removal, Action undo)
    {
        ArgumentNullException.ThrowIfNull(removal);

        _notifications.Show(Format(Strings.Deleted, removal.Label), Strings.Undo, undo);
    }

    /// <inheritdoc />
    public void ShowRestored(ListRemoval removal)
    {
        ArgumentNullException.ThrowIfNull(removal);

        _notifications.Show(Format(Strings.Restored, removal.Label));
    }

    /// <inheritdoc />
    public void ShowAdded(int added, string listName) => _notifications.Show(Strings.ItemsAdded(added));

    private static string Format(string format, string argument)
        => string.Format(CultureInfo.CurrentCulture, format, argument);
}
