namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// What the items picked in a catalog are for.
/// </summary>
public enum PickMode
{
    /// <summary>
    /// A new list, built from the picked items only.
    /// </summary>
    NewList,

    /// <summary>
    /// More items for a list that already exists; the items it holds cannot be picked again.
    /// </summary>
    AddToList,
}
