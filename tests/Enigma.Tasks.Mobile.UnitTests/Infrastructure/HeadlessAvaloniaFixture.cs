using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// The headless platform with the phone's application, as a head starts it.
/// </summary>
public sealed class HeadlessAvaloniaFixture : HeadlessAvaloniaFixture<HeadApp>;

/// <summary>
/// The collection every headless UI test belongs to, so they share the one Avalonia platform and
/// never run concurrently on it.
/// </summary>
/// <remarks>
/// Nor beside the tests of any other: some of these change the language, which is one for the process.
/// </remarks>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class HeadlessCollection : ICollectionFixture<HeadlessAvaloniaFixture>
{
    /// <summary>
    /// The collection's name.
    /// </summary>
    public const string Name = "headless-avalonia";
}
