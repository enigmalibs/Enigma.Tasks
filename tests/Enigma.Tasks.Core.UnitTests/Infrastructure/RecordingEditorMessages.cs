using System;
using System.Collections.Generic;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// What an editor said, for a test that has no user interface.
/// </summary>
public sealed class RecordingEditorMessages : IEditorMessages
{
    /// <summary>
    /// Gets everything that was said, in order.
    /// </summary>
    public List<string> Said { get; } = [];

    /// <summary>
    /// Gets what undoes the last deletion.
    /// </summary>
    public Action? Undo { get; private set; }

    /// <inheritdoc />
    public void ShowDeleted(ListRemoval removal, Action undo)
    {
        ArgumentNullException.ThrowIfNull(removal);

        Said.Add($"deleted {removal.Label}");
        Undo = undo;
    }

    /// <inheritdoc />
    public void ShowRestored(ListRemoval removal)
    {
        ArgumentNullException.ThrowIfNull(removal);

        Said.Add($"restored {removal.Label}");
    }

    /// <inheritdoc />
    public void ShowAdded(int added, string listName) => Said.Add($"added {added} to {listName}");
}
