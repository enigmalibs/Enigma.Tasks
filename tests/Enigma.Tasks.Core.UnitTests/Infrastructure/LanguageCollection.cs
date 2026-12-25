using Xunit;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// The tests that change the language. It is one for the whole process, so they run beside no other.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LanguageCollection
{
    /// <summary>
    /// The collection's name.
    /// </summary>
    public const string Name = "language";
}
