using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// The lists there are and the one that is open: the part of <see cref="IActiveListService"/> a page shows.
/// </summary>
public interface IKnownLists
{
    /// <summary>
    /// Gets the lists in the workspace, in the user's order; by name until one is moved.
    /// </summary>
    IReadOnlyList<WorkspaceEntry> Entries { get; }

    /// <summary>
    /// Gets the list being edited, if any.
    /// </summary>
    WorkspaceEntry? Current { get; }

    /// <summary>
    /// Raised when a list is added, removed, renamed or moved.
    /// </summary>
    event EventHandler? EntriesChanged;

    /// <summary>
    /// Raised when a different list is opened.
    /// </summary>
    event EventHandler? CurrentChanged;

    /// <summary>
    /// Raised when a list's contents changed, with the list that did.
    /// </summary>
    event EventHandler<WorkspaceEntry>? Touched;

    /// <summary>
    /// Opens a list.
    /// </summary>
    /// <param name="entry">The list to open, or <see langword="null"/> to close the current one.</param>
    void Open(WorkspaceEntry? entry);
}
