using System;
using System.Threading;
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
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan Almost = Delay - TimeSpan.FromMilliseconds(1);

    private readonly RecordingListWriter _writer = new();
    private readonly ManualTime _time = new();

    [Fact]
    public async Task Schedule_WritesOnceTheChangesStop()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        _time.Advance(Almost);
        Assert.True(scheduler.HasPending);
        Assert.Empty(_writer.Saved);

        _time.Advance(TimeSpan.FromMilliseconds(1));

        await _writer.Started.WaitAsync(TestContext.Current.CancellationToken);
        Assert.False(scheduler.HasPending);
        await scheduler.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["a: Essai"], _writer.Saved);
    }

    [Fact]
    public async Task Schedule_StartsTheWaitAgainAtEachChange()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        _time.Advance(Almost);
        scheduler.Schedule(entry);
        _time.Advance(Almost);

        Assert.True(scheduler.HasPending);
        Assert.Equal(1, _time.Waiting);
        Assert.Empty(_writer.Saved);
    }

    [Fact]
    public async Task Schedule_CoalescesABurstIntoOneWrite()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        scheduler.Schedule(entry);
        scheduler.Schedule(entry);

        Assert.True(scheduler.HasPending);
        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(["a: Essai"], _writer.Saved);
        Assert.False(scheduler.HasPending);
    }

    [Fact]
    public async Task Schedule_KeepsSeveralListsApart()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);

        scheduler.Schedule(Entry("a"));
        scheduler.Schedule(Entry("b"));

        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, _writer.Saved.Count);
        Assert.Contains("a: Essai", _writer.Saved);
        Assert.Contains("b: Essai", _writer.Saved);
    }

    /// <summary>
    /// One is made at every change: none may be left to the garbage collector.
    /// </summary>
    [Theory(Timeout = 30_000)]
    [InlineData("replaced")]
    [InlineData("flushed")]
    [InlineData("elapsed")]
    [InlineData("discarded")]
    public async Task HoweverTheWaitEnds_ItsSourceIsReleased(string ending)
    {
        using SaveScheduler scheduler = new(_writer, Delay, _time);
        scheduler.Schedule(Entry("a"));
        CancellationTokenSource source = Assert.IsType<CancellationTokenSource>(scheduler.DelayOf("a"));
        Assert.False(IsReleased(source));

        switch (ending)
        {
            case "replaced":
                scheduler.Schedule(Entry("a"));
                break;

            case "flushed":
                await scheduler.FlushAsync(TestContext.Current.CancellationToken);
                break;

            case "elapsed":
                _time.Advance(Delay);
                break;

            default:
                scheduler.Dispose();
                break;
        }

        while (!IsReleased(source))
        {
            await Task.Delay(1, TestContext.Current.CancellationToken);
        }

        Assert.NotSame(source, scheduler.DelayOf("a"));
    }

    [Fact]
    public async Task FlushAsync_WithNothingWaiting_DoesNothing()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);

        await scheduler.FlushAsync(TestContext.Current.CancellationToken);

        Assert.Empty(_writer.Saved);
    }

    [Fact]
    public async Task DisposeAsync_WritesWhatIsStillWaiting()
    {
        SaveScheduler scheduler = new(_writer, Delay, _time);
        scheduler.Schedule(Entry("a"));

        await scheduler.DisposeAsync();

        Assert.Equal(["a: Essai"], _writer.Saved);
    }

    [Fact]
    public async Task AFailedWrite_IsReportedRatherThanThrownAtWhoeverWasTyping()
    {
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        _writer.Failure = new UnauthorizedAccessException("lecture seule");
        TaskCompletionSource<WorkspaceSaveFailedEventArgs> failed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        scheduler.SaveFailed += (_, e) => failed.SetResult(e);

        scheduler.Schedule(Entry("a"));
        _time.Advance(Delay);

        WorkspaceSaveFailedEventArgs failure = await failed.Task.WaitAsync(TestContext.Current.CancellationToken);
        Assert.Equal("lecture seule", failure.Exception.Message);
        Assert.Equal("a", failure.Entry.Id);
    }

    [Fact]
    public async Task AWriteUnderWay_IsNotDisturbedByFurtherChanges()
    {
        TaskCompletionSource hold = new();
        _writer.Hold = hold.Task;
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        WorkspaceEntry entry = Entry("a");

        scheduler.Schedule(entry);
        _time.Advance(Delay);
        await _writer.Started.WaitAsync(TestContext.Current.CancellationToken);
        entry.List.Name = "Later";
        scheduler.Schedule(entry);

        Task flush = scheduler.FlushAsync(TestContext.Current.CancellationToken);
        Assert.False(flush.IsCompleted);

        hold.SetResult();
        await flush;

        // The first one finished, on what the list was then, before the second one started.
        Assert.Equal(["a: Essai", "a: Later"], _writer.Saved);
    }

    /// <summary>
    /// Whoever asked has gone, and the change is still one that was made.
    /// </summary>
    [Fact]
    public async Task ACancelledFlush_StopsWaiting_AndWritesAllTheSame()
    {
        using CancellationTokenSource leaving = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        TaskCompletionSource hold = new();
        _writer.Hold = hold.Task;
        await using SaveScheduler scheduler = new(_writer, Delay, _time);
        scheduler.Schedule(Entry("a"));
        scheduler.Schedule(Entry("b"));

        Task flush = scheduler.FlushAsync(leaving.Token);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => flush);

        hold.SetResult();
        await scheduler.FlushAsync(TestContext.Current.CancellationToken);
        Assert.Equal(["a: Essai", "b: Essai"], _writer.Saved);
    }

    private static WorkspaceEntry Entry(string id) => new(id, new TaskList("Essai"));

    private static bool IsReleased(CancellationTokenSource source)
    {
        try
        {
            _ = source.Token;

            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }
}
