using System;
using System.IO;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// What a handled failure leaves in the log, and what never gets there.
/// </summary>
public sealed class LoggerExtensionsTests
{
    private readonly RecordingLog _log = new();

    [Fact]
    public void AFailure_IsAnErrorWithItsException()
    {
        IOException refusal = new("The disk is full.");

        _log.CreateLogger("Lists").LogFailure(refusal, "Saving a list");

        Assert.Equal(new LogEntry("Lists", LogLevel.Error, "Saving a list failed", refusal), Assert.Single(_log.Entries));
    }

    [Fact]
    public void AFileThatIsNotAList_IsOnlyNoted()
    {
        ListValidationException refusal = new(new ListValidationError("bad-json", "$", "Not JSON."));

        _log.CreateLogger("Lists").LogFailure(refusal, "Importing a file");

        LogEntry entry = Assert.Single(_log.Entries);
        Assert.Equal((LogLevel.Information, null), (entry.Level, entry.Exception));
        Assert.Equal("Importing a file: the file is not one that can be read", entry.Message);
    }

    [Fact]
    public void AListThatSomebodyElseChanged_IsNotNamed()
    {
        ListChangedElsewhereException refusal = new("Someone else changed \"Birthday surprise\".", isGone: false);

        _log.CreateLogger("Lists").LogFailure(refusal, "Saving a list");

        LogEntry entry = Assert.Single(_log.Entries);
        Assert.Equal((LogLevel.Information, null), (entry.Level, entry.Exception));
        Assert.Equal("Saving a list: somebody else changed the list first", entry.Message);
    }
}
