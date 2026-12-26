using System;
using System.IO;
using System.Text.Json;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The one rule on what both applications report themselves, and what they leave to the last resort.
/// </summary>
public sealed class ExceptionExtensionsTests
{
    /// <summary>
    /// Gets what a file, the database, a server or the password store fails with.
    /// </summary>
    public static TheoryData<Exception> Expected { get; } =
    [
        new IOException("The disk is full."),
        new UnauthorizedAccessException("Not yours."),
        new ListValidationException(new ListValidationError("bad-json", "$", "Not JSON.")),
        new ListStorageException("The server could not be reached."),
        new SecretStoreException("locked"),
        new SettingsNotSavedException(new IOException("The disk is full.")),
    ];

    /// <summary>
    /// Gets what only a mistake in the application throws, and what is no failure at all.
    /// </summary>
    public static TheoryData<Exception> Unexpected { get; } =
    [
        new InvalidOperationException("Sequence contains no elements."),
        new NotSupportedException(),
        new NullReferenceException(),
        new ArgumentNullException("entry"),
        new JsonException(),
        new OperationCanceledException(),
    ];

    [Theory]
    [MemberData(nameof(Expected))]
    public void WhatTheWorldOutsideRefuses_IsExpected(Exception exception) => Assert.True(exception.IsExpected);

    [Theory]
    [MemberData(nameof(Unexpected))]
    public void WhatTheApplicationDoesWrong_IsNot(Exception exception) => Assert.False(exception.IsExpected);

    /// <summary>
    /// Gets what the application says for itself, which is passed on as it is.
    /// </summary>
    public static TheoryData<Exception> Ours { get; } =
    [
        new ListValidationException(new ListValidationError("bad-json", "$", "Not JSON.")),
        new ListStorageException("The server could not be reached."),
        new SecretStoreException("The keyring is locked."),
        new SettingsNotSavedException(new IOException()),
    ];

    /// <summary>
    /// Gets what the system says, which is for a developer, and the sentence that takes its place.
    /// </summary>
    public static TheoryData<Exception, string> Systems { get; } = new()
    {
        { new UnauthorizedAccessException("Access to the path '/home/jo/x' is denied."), "The application has no access to this file or folder." },
        { new FileNotFoundException("Could not find file '/home/jo/x'."), "The file or folder was not found." },
        { new DirectoryNotFoundException("Could not find a part of the path '/home/jo/x'."), "The file or folder was not found." },
        { new IOException("No space left on device : '/home/jo/x'", 28), "The disk is full." },
        { new IOException("There is not enough space on the disk.", unchecked((int)0x80070070)), "The disk is full." },
        { new IOException("The process cannot access the file '/home/jo/x'."), "The file could not be read or written." },
        { new JsonException("Expected a ':'.", null, 3, 5), "There is a mistake on line 4." },
        { new JsonException("The JSON value could not be converted.", "$.theme", 0, 9), "One of its values is not one this application knows." },
        { new InvalidOperationException("Sequence contains no elements."), "Something went wrong. The last thing you did may not be complete." },
    };

    [Theory]
    [MemberData(nameof(Ours))]
    public void WhatTheApplicationSays_IsPassedOn(Exception exception) => Assert.Equal(exception.Message, exception.Explanation);

    [Theory]
    [MemberData(nameof(Systems))]
    public void WhatTheSystemSays_IsExplained(Exception exception, string explanation)
        => Assert.Equal(explanation, exception.Explanation);

    /// <summary>
    /// A real one, as .NET makes it here.
    /// </summary>
    [Fact]
    public void AFileThatIsNotThere_IsExplained()
        => Assert.Equal(
            "The file or folder was not found.",
            Assert.Throws<FileNotFoundException>(() => File.ReadAllText(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()))).Explanation);
}
