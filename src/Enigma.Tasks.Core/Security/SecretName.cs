using System;
using System.Linq;

namespace Enigma.Tasks.Core.Security;

/// <summary>
/// The rule every <see cref="ISecretStore"/> holds a secret's name to: it becomes a file name in one
/// store and a command's argument in another.
/// </summary>
public static class SecretName
{
    /// <summary>
    /// Refuses a name that is not 1 to 64 lower-case letters, digits and dashes.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <exception cref="ArgumentException">The name breaks the rule.</exception>
    public static void ThrowIfInvalid(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        if (name.Length is 0 or > 64 ||
            !name.All(character => char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '-'))
        {
            throw new ArgumentException("A secret's name is 1 to 64 lower-case letters, digits and dashes.", nameof(name));
        }
    }
}
