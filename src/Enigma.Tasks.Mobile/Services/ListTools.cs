using System;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// What every page that shows lists works with: which there are and which one is open, what can be done to a
/// whole one, and what changes the open one.
/// </summary>
/// <remarks>
/// The three always go together, and have to be about the same kind: <see cref="CatalogTools"/> is this for the
/// catalogs, so that a page cannot be given the lists' actions over the catalogs.
/// </remarks>
public class ListTools
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entries">Which lists there are, and which one is open.</param>
    /// <param name="actions">What can be done to a whole list.</param>
    /// <param name="editor">Changes the open list.</param>
    public ListTools(IActiveListService entries, IListActions actions, IListEditor editor)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(actions);
        ArgumentNullException.ThrowIfNull(editor);

        Entries = entries;
        Order = entries;
        Actions = actions;
        Editor = editor;
    }

    /// <summary>
    /// Gets which lists there are, and which one is open.
    /// </summary>
    public IKnownLists Entries { get; }

    /// <summary>
    /// Gets what changes the order they are in.
    /// </summary>
    public IListOrder Order { get; }

    /// <summary>
    /// Gets what can be done to a whole list.
    /// </summary>
    public IListActions Actions { get; }

    /// <summary>
    /// Gets what changes the open list.
    /// </summary>
    public IListEditor Editor { get; }
}
