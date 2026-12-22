using System;
using System.IO;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The database could not do what was asked of it.
/// </summary>
/// <remarks>
/// An <see cref="IOException"/> because that is what it means to a caller — storage failed, the list in
/// memory is intact — and because the engine's own exception type must not leak out of the repository:
/// the applications would otherwise have to know which engine they run on.
/// </remarks>
public sealed class ListStorageException : IOException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="message">What went wrong, ready to show.</param>
    /// <param name="innerException">The engine's own exception, if there was one.</param>
    public ListStorageException(string message, Exception? innerException = null)
        : base(message, innerException)
    {
    }
}
