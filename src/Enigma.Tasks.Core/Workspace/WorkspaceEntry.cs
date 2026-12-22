using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// One list in the workspace: which one it is, and what is in it.
/// </summary>
public sealed class WorkspaceEntry
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="id">The list's identity.</param>
    /// <param name="list">The list itself.</param>
    public WorkspaceEntry(string id, TaskList list)
    {
        Id = id;
        List = list;
    }

    /// <summary>
    /// Gets the list's identity, which renaming it does not change.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the list.
    /// </summary>
    public TaskList List { get; }
}
