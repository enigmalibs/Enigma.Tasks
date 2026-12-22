using System;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The debounce between ticking a box and the list being stored.
/// </summary>
public sealed class SaveSchedulerTests
{
    private static readonly TimeSpan Delay = TimeSpan.FromMilliseconds(40);
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly RecordingWorkspaceStore _store = new();

    [Fact]
    public async Task Schedule_WritesOnceTheChangesStop()
    {
        await using SaveScheduler scheduler = new(_store, Delay);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);

        await WaitUntil(() => _store.Saved.Count == 1);
        Assert.Equal(["a: Essai"], _store.Saved);
        Assert.False(scheduler.HasPending);
    }

    [Fact]
    public async Task Schedule_CoalescesABurstIntoOneWrite()
    {
        await using SaveScheduler scheduler = new(_store, TimeSpan.FromSeconds(30));
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        scheduler.Schedule(entry);
        scheduler.Schedule(entry);

        Assert.True(scheduler.HasPending);
        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["a: Essai"], _store.Saved);
        Assert.False(scheduler.HasPending);
    }

    [Fact]
    public async Task Schedule_KeepsSeveralListsApart()
    {
        await using SaveScheduler scheduler = new(_store, TimeSpan.FromSeconds(30));

        scheduler.Schedule(Entry("a"));
        scheduler.Schedule(Entry("b"));

        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, _store.Saved.Count);
        Assert.Contains("a: Essai", _store.Saved);
        Assert.Contains("b: Essai", _store.Saved);
    }

    [Fact]
    public async Task FlushAsync_WithNothingWaiting_DoesNothing()
    {
        await using SaveScheduler scheduler = new(_store, Delay);

        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Empty(_store.Saved);
    }

    [Fact]
    public async Task DisposeAsync_WritesWhatIsStillWaiting()
    {
        SaveScheduler scheduler = new(_store, TimeSpan.FromSeconds(30));
        scheduler.Schedule(Entry("a"));

        await scheduler.DisposeAsync();

        Assert.Equal(["a: Essai"], _store.Saved);
    }

    [Fact]
    public async Task AFailedWrite_IsReportedRatherThanThrownAtWhoeverWasTyping()
    {
        await using SaveScheduler scheduler = new(_store, Delay);
        _store.Failure = new UnauthorizedAccessException("lecture seule");
        WorkspaceSaveFailedEventArgs? failure = null;
        scheduler.SaveFailed += (_, e) => failure = e;

        scheduler.Schedule(Entry("a"));

        await WaitUntil(() => failure is not null);
        Assert.Equal("lecture seule", failure?.Exception.Message);
        Assert.Equal("a", failure?.Entry.Id);
    }

    [Fact]
    public async Task AWriteUnderWay_IsNotDisturbedByFurtherChanges()
    {
        TaskCompletionSource hold = new();
        _store.Hold = hold.Task;
        await using SaveScheduler scheduler = new(_store, Delay);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        await WaitUntil(() => !scheduler.HasPending);
        entry.List.Name = "Later";
        scheduler.Schedule(entry);

        Task flush = scheduler.FlushAsync(TestContext.Current.CancellationToken);
        Assert.False(flush.IsCompleted);

        hold.SetResult();
        await flush;

        // The first one finished, on what the list was then, before the second one started.
        Assert.Equal(["a: Essai", "a: Later"], _store.Saved);
    }

    private static WorkspaceEntry Entry(string id) => new(id, new TaskList("Essai"));

    /// <summary>
    /// Waits for something the scheduler does on its own timer, polling rather than sleeping a
    /// fixed time so the test is neither slow nor flaky.
    /// </summary>
    /// <param name="condition">What to wait for.</param>
    /// <returns>A task that completes once the condition holds.</returns>
    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + Patience;

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The scheduler did not get there in time.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
