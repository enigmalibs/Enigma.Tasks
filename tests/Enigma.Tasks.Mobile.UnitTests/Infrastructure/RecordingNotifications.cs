using System;
using System.Collections.Generic;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// An <see cref="INotificationService"/> that keeps what it was asked to show.
/// </summary>
public sealed class RecordingNotifications : INotificationService
{
    /// <summary>
    /// Gets the messages, in order.
    /// </summary>
    public List<string> Shown { get; } = [];

    /// <inheritdoc />
    public void Show(string message, string? actionText = null, Action? action = null) => Shown.Add(message);

    /// <inheritdoc />
    public void Dismiss()
    {
    }
}
