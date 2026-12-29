using System;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The database works, but does not take what is in this list: a character it cannot hold, or an identity that is
/// taken.
/// </summary>
/// <remarks>Trying again would be refused again, and says nothing about the other lists.</remarks>
public sealed class ListRefusedException : ListStorageException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="message">What went wrong, ready to show.</param>
    /// <param name="innerException">The engine's own exception, if there was one.</param>
    public ListRefusedException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
