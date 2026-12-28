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
    /// The list is stored with what somebody else changed in it since it was read. It has to be read again: what is
    /// stored is neither what was read nor what was given.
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
