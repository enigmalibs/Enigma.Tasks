using System;
using System.IO;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Resources;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// The settings changed, and their file could not be written. The change applies until the application is
/// closed; the message says so, in the user's language.
/// </summary>
public sealed class SettingsNotSavedException : IOException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="innerException">What stopped the file from being written.</param>
    public SettingsNotSavedException(Exception innerException)
        : base(CoreText.SettingsNotSaved(Reason(innerException)), innerException)
    {
    }

    private static string Reason(Exception innerException)
    {
        ArgumentNullException.ThrowIfNull(innerException);

        return innerException.Explanation;
    }
}
