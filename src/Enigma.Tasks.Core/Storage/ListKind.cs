namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// What a stored list is for.
/// </summary>
public enum ListKind
{
    /// <summary>
    /// A checklist: something to tick off.
    /// </summary>
    List,

    /// <summary>
    /// A catalog: a collection lists are built from, with nothing ticked.
    /// </summary>
    Catalog,
}
