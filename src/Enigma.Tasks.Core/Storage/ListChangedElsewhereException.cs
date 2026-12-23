namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// A save was refused because the list is not the one that was read any more.
/// </summary>
/// <remarks>
/// Trying again would be refused again: the list has to be read again first.
/// </remarks>
public sealed class ListChangedElsewhereException : ListStorageException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="message">What happened, ready to show.</param>
    /// <param name="isGone">Whether the list is not there any more, rather than changed.</param>
    public ListChangedElsewhereException(string message, bool isGone)
        : base(message)
        => IsGone = isGone;

    /// <summary>
    /// Gets a value indicating whether the list was deleted, or is no longer shared with this person.
    /// </summary>
    public bool IsGone { get; }
}
