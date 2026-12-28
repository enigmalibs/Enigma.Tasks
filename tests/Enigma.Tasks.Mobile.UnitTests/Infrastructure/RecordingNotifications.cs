using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Tasks.Mobile.Services;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// An <see cref="INotificationService"/> that keeps what it was asked to show.
/// </summary>
public sealed class RecordingNotifications : INotificationService
{
    private TaskCompletionSource _next = new();

    /// <summary>
    /// Gets the messages, in order.
    /// </summary>
    public List<string> Shown { get; } = [];

    /// <inheritdoc />
    public void Show(string message, string? actionText = null, Action? action = null)
    {
        Shown.Add(message);

        TaskCompletionSource waited = _next;
        _next = new TaskCompletionSource();
        waited.SetResult();
    }

    /// <summary>
    /// Waits, on the UI thread, for a message about something nobody waits for.
    /// </summary>
    /// <param name="count">How many messages there are by then, the ones shown before included.</param>
    /// <returns>The last of them.</returns>
    public async Task<string> WaitForAsync(int count)
    {
        while (Shown.Count < count)
        {
            await _next.Task.WaitAsync(TestContext.Current.CancellationToken);
        }

        return Shown[count - 1];
    }

    /// <inheritdoc />
    public void Dismiss()
    {
    }
}
