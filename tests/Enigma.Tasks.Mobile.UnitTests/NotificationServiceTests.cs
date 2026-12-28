using System;
using System.Threading.Tasks;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.Services;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The snackbar: what it shows, what its action does, and that it goes away by itself.
/// </summary>
public sealed class NotificationServiceTests
{
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(1);

    private readonly ManualTime _time = new();
    private readonly NotificationService _notifications;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public NotificationServiceTests() => _notifications = new NotificationService(_time);

    [Fact]
    public void Show_DisplaysTheMessageWithoutAnAction()
    {
        _notifications.Show("Saved.");

        Assert.True(_notifications.IsVisible);
        Assert.Equal("Saved.", _notifications.Message);
        Assert.False(_notifications.HasAction);
    }

    [Fact]
    public void Action_RunsOnceAndDismisses()
    {
        int runs = 0;
        _notifications.Show("Item deleted.", "Undo", () => runs++);

        Assert.True(_notifications.HasAction);
        Assert.Equal("Undo", _notifications.ActionText);

        _notifications.ActionCommand.Execute(null);
        _notifications.ActionCommand.Execute(null);

        Assert.Equal(1, runs);
        Assert.False(_notifications.IsVisible);
    }

    [Fact]
    public void ActionTextWithoutAnAction_ShowsNoButton()
    {
        _notifications.Show("Nothing to undo.", "Undo");

        Assert.False(_notifications.HasAction);
    }

    [Fact]
    public void Show_ReplacesTheMessageAndItsAction()
    {
        int runs = 0;
        _notifications.Show("First.", "Undo", () => runs++);
        _notifications.Show("Second.");

        _notifications.ActionCommand.Execute(null);

        Assert.Equal("Second.", _notifications.Message);
        Assert.Equal(0, runs);
    }

    [Fact]
    public async Task AMessage_GoesAwayByItself()
    {
        Task gone = HiddenAsync();
        _notifications.Show("Saved.");

        _time.Advance(NotificationService.MessageDuration - Moment);
        Assert.True(_notifications.IsVisible);

        _time.Advance(Moment);
        await gone.WaitAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task AMessageWithAnAction_StaysLonger()
    {
        Task gone = HiddenAsync();
        _notifications.Show("Item deleted.", "Undo", () => { });

        _time.Advance(NotificationService.ActionDuration - Moment);
        Assert.True(_notifications.IsVisible);

        _time.Advance(Moment);
        await gone.WaitAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public void AReplacedMessage_IsNotDismissedByTheOldTimer()
    {
        _notifications.Show("First.");
        _time.Advance(NotificationService.MessageDuration - Moment);
        _notifications.Show("Second.");

        // The first one's timer is gone, and not only late.
        Assert.Equal(1, _time.Waiting);
        _time.Advance(NotificationService.MessageDuration - Moment);

        Assert.True(_notifications.IsVisible);
        Assert.Equal("Second.", _notifications.Message);
    }

    private Task HiddenAsync()
    {
        TaskCompletionSource hidden = new(TaskCreationOptions.RunContinuationsAsynchronously);
        _notifications.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NotificationService.IsVisible) && !_notifications.IsVisible)
            {
                hidden.SetResult();
            }
        };

        return hidden.Task;
    }
}
