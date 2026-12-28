namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// What became of a save.
/// </summary>
public enum UpdateResult
{
    /// <summary>
    /// The list is stored, one version further.
    /// </summary>
    Saved,

    /// <summary>
    /// The list is stored together with what somebody else changed in it since it was read: what is stored is not what
    /// was given. It has to be read again; until then, its changes go on being made to the version it was read at.
    /// </summary>
    Merged,

    /// <summary>
    /// Somebody else saved the list since it was read. Nothing was written.
    /// </summary>
    Changed,

    /// <summary>
    /// The list was deleted, or is no longer shared with the person saving it. Nothing was written.
    /// </summary>
    Gone,
}
