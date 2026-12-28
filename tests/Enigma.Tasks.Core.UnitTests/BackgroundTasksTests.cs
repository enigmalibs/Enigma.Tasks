using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What happens to the failure of a task nobody waits for.
/// </summary>
/// <remarks>
/// The tasks have ended before they are watched, so everything has happened by the time <c>Watch</c> returns.
/// </remarks>
public sealed class BackgroundTasksTests : IFailureReporter
{
    private readonly RecordingLog _log = new();
    private readonly BackgroundTasks _tasks;
    private string? _reported;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public BackgroundTasksTests() => _tasks = new BackgroundTasks(this, _log.CreateLogger<BackgroundTasks>());

    void IFailureReporter.Report(string message) => _reported = _reported is null ? message : _reported + message;

    [Fact]
    public void WhatADiskRefuses_IsExplained()
    {
        IOException refusal = new("No space left on device", 28);

        _tasks.Watch(Task.FromException(refusal));

        Assert.Equal("The disk is full.", _reported);
        Assert.Equal((LogLevel.Error, refusal), LastLogged());
    }

    [Fact]
    public void WhatNobodyExpected_IsSaidWithoutItsDetails_AndLogged()
    {
        InvalidOperationException bug = new("Object _x is null.");

        _tasks.Watch(Task.FromException(bug));

        Assert.Equal("Something went wrong. The last thing you did may not be complete.", _reported);
        Assert.Equal((LogLevel.Error, bug), LastLogged());
    }

    [Fact]
    public void QuietlyWatched_AFailureIsOnlyLogged()
    {
        IOException refusal = new("No space left on device", 28);

        _tasks.WatchQuietly(Task.FromException(refusal));

        Assert.Null(_reported);
        Assert.Equal((LogLevel.Error, refusal), LastLogged());
    }

    [Fact]
    public void WhatEndsOrIsCancelled_SaysNothing()
    {
        _tasks.Watch(Task.CompletedTask);
        _tasks.Watch(Task.FromCanceled(new CancellationToken(canceled: true)));

        Assert.Null(_reported);
        Assert.Empty(_log.Entries);
    }

    [Fact]
    public async Task ATaskThatFailsLater_IsReportedToo()
    {
        TaskCompletionSource work = new();
        TaskCompletionSource<string> told = new(TaskCreationOptions.RunContinuationsAsynchronously);
        BackgroundTasks tasks = new(new Teller(told), _log.CreateLogger<BackgroundTasks>());

        tasks.Watch(work.Task);
        Assert.False(told.Task.IsCompleted);
        work.SetException(new IOException("No space left on device", 28));

        Assert.Equal("The disk is full.", await told.Task.WaitAsync(TestContext.Current.CancellationToken));
    }

    private (LogLevel Level, Exception? Exception) LastLogged()
    {
        LogEntry entry = Assert.Single(_log.Entries);

        return (entry.Level, entry.Exception);
    }

    private sealed class Teller(TaskCompletionSource<string> told) : IFailureReporter
    {
        public void Report(string message) => told.SetResult(message);
    }
}
