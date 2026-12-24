namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// What became of a request to share a list.
/// </summary>
public enum ShareOutcome
{
    /// <summary>
    /// The other person has the list now.
    /// </summary>
    Shared,

    /// <summary>
    /// The other person already had it.
    /// </summary>
    AlreadyShared,

    /// <summary>
    /// Nobody of that name uses this database.
    /// </summary>
    UnknownUser,

    /// <summary>
    /// The name is the caller's own.
    /// </summary>
    Self,

    /// <summary>
    /// The list belongs to somebody else, or is not there any more.
    /// </summary>
    NotOwner,
}
