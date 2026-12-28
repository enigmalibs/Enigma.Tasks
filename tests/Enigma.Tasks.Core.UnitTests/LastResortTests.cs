using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What becomes of an exception nothing caught.
/// </summary>
public sealed class LastResortTests : IDisposable, IFailureReporter
{
    private readonly RecordingLog _log = new();
    private readonly List<string> _reported = [];
    private readonly LastResort _lastResort;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public LastResortTests() => _lastResort = new LastResort(this, _log.CreateLogger<LastResort>());

    void IFailureReporter.Report(string message) => _reported.Add(message);

    /// <inheritdoc />
    public void Dispose() => _lastResort.Dispose();

    [Fact]
    public void EveryException_IsLogged_AndTheUserIsToldOnce()
    {
        InvalidOperationException first = new("One.");
        InvalidOperationException second = new("Two.");

        _lastResort.Handle(first);
        _lastResort.Handle(second);

        Assert.Equal(["Something went wrong. The last thing you did may not be complete."], _reported);
        Assert.Equal(
            [(LogLevel.Critical, first), (LogLevel.Critical, second)],
            _log.Entries.Select(entry => (entry.Level, (InvalidOperationException?)entry.Exception)));
    }

    [Fact]
    public void WhatEndsTheProcess_IsLogged()
    {
        InvalidOperationException bug = new("The end.");

        _lastResort.OnUnhandledException(this, new UnhandledExceptionEventArgs(bug, isTerminating: true));

        LogEntry entry = Assert.Single(_log.Entries);
        Assert.Equal((LogLevel.Critical, bug), (entry.Level, entry.Exception));
        Assert.Empty(_reported);
    }

    /// <summary>
    /// The event is the process's: another test's task may be in the log too.
    /// </summary>
    [Fact]
    public void WhatADiscardedTaskTookWithIt_IsLogged_UntilTheApplicationIsLeft()
    {
        _lastResort.Subscribe();
        Discard("Seen.");
        Collect();

        _lastResort.Dispose();
        Discard("Not seen.");
        Collect();

        string?[] messages = [.. _log.Entries.Select(entry => entry.Exception?.InnerException?.Message)];
        Assert.Contains("Seen.", messages);
        Assert.DoesNotContain("Not seen.", messages);
        Assert.All(_log.Entries, entry => Assert.Equal(LogLevel.Critical, entry.Level), throwIfEmpty: true);
    }

    /// <summary>
    /// A command that is cancelled throws that at the thread of the user interface.
    /// </summary>
    [Fact]
    public void WhatWasCancelled_IsNoMistake()
    {
        _lastResort.Handle(new TaskCanceledException());

        Assert.Empty(_log.Entries);
        Assert.Empty(_reported);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Discard(string message) => _ = Task.FromException(new InvalidOperationException(message));

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
    }
}
