namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The list that was saved is not the one that was read any more: the save was refused, or merged with what is there.
/// </summary>
/// <remarks>
/// Trying again would end the same way: the list has to be read again first.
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
