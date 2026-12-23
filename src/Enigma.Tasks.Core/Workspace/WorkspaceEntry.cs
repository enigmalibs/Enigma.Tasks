using System;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// One list in the workspace: which one it is, what is in it, and who has it.
/// </summary>
public sealed class WorkspaceEntry
{
    private readonly State _state;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="id">The list's identity.</param>
    /// <param name="list">The list itself.</param>
    public WorkspaceEntry(string id, TaskList list)
        : this(id, list, new State())
    {
    }

    private WorkspaceEntry(string id, TaskList list, State state)
    {
        Id = id;
        List = list;
        _state = state;
    }

    /// <summary>
    /// Gets the list's identity, which renaming it does not change.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the list.
    /// </summary>
    public TaskList List { get; }

    /// <summary>
    /// Gets who has the list, as of the last time it was read or shared from here.
    /// </summary>
    public ListSharing Sharing
    {
        get => _state.Sharing;
        internal set => _state.Sharing = value;
    }

    /// <summary>
    /// Gets or sets the version of the stored list this entry's changes are made to.
    /// </summary>
    internal int Version
    {
        get => _state.Version;
        set => _state.Version = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the list was deleted from here: a save that was still
    /// waiting has nothing to do any more.
    /// </summary>
    internal bool IsDeleted
    {
        get => _state.IsDeleted;
        set => _state.IsDeleted = value;
    }

    /// <summary>
    /// Brings the entry up to date with what the store just read, when the list itself is as it was.
    /// </summary>
    /// <param name="read">What the store read.</param>
    /// <returns>
    /// <see langword="true"/> when this entry can go on standing for the list, so that whatever shows it
    /// has nothing to rebuild; <see langword="false"/> when <paramref name="read"/> has to take its place.
    /// </returns>
    public bool TryRefreshFrom(WorkspaceEntry read)
    {
        ArgumentNullException.ThrowIfNull(read);

        // The content too: a change whose save failed is only here, at an unchanged version.
        if (!string.Equals(Id, read.Id, StringComparison.Ordinal)
            || Version != read.Version
            || !string.Equals(ListJsonSerializer.Serialize(List), ListJsonSerializer.Serialize(read.List), StringComparison.Ordinal))
        {
            return false;
        }

        Sharing = read.Sharing;

        return true;
    }

    /// <summary>
    /// Copies the entry as it is now, to be written while the original goes on changing.
    /// </summary>
    /// <returns>
    /// An entry with a copy of the list. The rest is shared, not copied: saving either one moves both to
    /// the next version.
    /// </returns>
    public WorkspaceEntry Snapshot() => new(Id, List.Snapshot(), _state);

    /// <summary>
    /// What an entry has in common with its snapshots.
    /// </summary>
    private sealed class State
    {
        public ListSharing Sharing { get; set; } = ListSharing.Private;

        public int Version { get; set; } = 1;

        public bool IsDeleted { get; set; }
    }
}
