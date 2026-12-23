using System;
using System.Linq;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The names people go by in a database.
/// </summary>
/// <remarks>
/// A name says whose lists are read; it proves nothing. Whoever can connect to a database can use any
/// name in it.
/// </remarks>
public static class Profiles
{
    /// <summary>
    /// The one person the local file belongs to.
    /// </summary>
    public const string Local = "Me";

    /// <summary>
    /// The longest name accepted, once trimmed.
    /// </summary>
    public const int MaxNameLength = 40;

    /// <summary>
    /// Says what is wrong with a name.
    /// </summary>
    /// <param name="name">The name, as typed.</param>
    /// <returns>A sentence ready to show, or <see langword="null"/> when the name can be used.</returns>
    public static string? Check(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "Enter your name.";
        }

        string trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            return "A name can be 40 characters at most.";
        }

        return trimmed.Any(char.IsControl) ? "A name cannot contain line breaks or control characters." : null;
    }

    /// <summary>
    /// Gets what a name is compared by: two spellings with the same key are the same person.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>The key.</returns>
    public static string Key(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return name.Trim().ToLowerInvariant();
    }
}
