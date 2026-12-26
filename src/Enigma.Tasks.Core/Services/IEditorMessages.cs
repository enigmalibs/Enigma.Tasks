using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// How an application says what an edit did, in its own words and its own place.
/// </summary>
public interface IEditorMessages
{
    /// <summary>
    /// Says that something was deleted, and how to get it back.
    /// </summary>
    /// <param name="removal">What was deleted.</param>
    /// <param name="undo">Puts it back, for an application that offers it with the message.</param>
    void ShowDeleted(ListRemoval removal, Action undo);

    /// <summary>
    /// Says that the last deletion was undone.
    /// </summary>
    /// <param name="removal">What came back.</param>
    void ShowRestored(ListRemoval removal);

    /// <summary>
    /// Says how many of the items picked in a catalog went into the list.
    /// </summary>
    /// <param name="added">How many; none when the list already held them all.</param>
    /// <param name="listName">The list's name.</param>
    void ShowAdded(int added, string listName);
}
