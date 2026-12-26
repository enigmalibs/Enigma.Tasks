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
}
