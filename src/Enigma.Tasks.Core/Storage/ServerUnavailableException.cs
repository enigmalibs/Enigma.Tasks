using System;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The server gave no answer: there is no network, or it is not running.
/// </summary>
/// <remarks>
/// This can end by itself, so asking again later makes sense. A server that answers and refuses, a password for one,
/// is a <see cref="ListStorageException"/> like any other: somebody has to do something about it first.
/// </remarks>
public sealed class ServerUnavailableException : ListStorageException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="message">What went wrong, ready to show.</param>
    /// <param name="innerException">The engine's own exception, if there was one.</param>
    public ServerUnavailableException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
