using System;
using System.IO;

namespace Enigma.Tasks.Core.Security;

/// <summary>
/// The system's protected storage could not do what was asked of it.
/// </summary>
public sealed class SecretStoreException : IOException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="message">What went wrong, ready to show.</param>
    /// <param name="innerException">The cause, if there was one.</param>
    public SecretStoreException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
