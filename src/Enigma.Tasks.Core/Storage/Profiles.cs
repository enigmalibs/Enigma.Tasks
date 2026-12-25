using System;
using System.Linq;
using Enigma.Tasks.Core.Resources;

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
    /// The one person the local file belongs to. Stored in the file, so the same in every language.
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
            return CoreText.NameMissing;
        }

        string trimmed = name.Trim();

        if (trimmed.Length > MaxNameLength)
        {
            return CoreText.NameTooLong(MaxNameLength);
        }

        return trimmed.Any(char.IsControl) ? CoreText.NameNotPrintable : null;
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
