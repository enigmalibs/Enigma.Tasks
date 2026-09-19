using System;
using System.Collections.Generic;
using Enigma.Tasks.App.Services;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// The library: every list in the workspace folder, and everything that reads or writes a file.
/// </summary>
public sealed class ListsPageViewModel : PageViewModelBase
{
    private readonly IActiveListService _lists;
    private readonly IWorkspaceStore _workspace;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="workspace">The folder they live in.</param>
    public ListsPageViewModel(IActiveListService lists, IWorkspaceStore workspace)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(workspace);

        _lists = lists;
        _workspace = workspace;
        _lists.EntriesChanged += (_, _) => OnEntriesChanged();
    }

    /// <summary>
    /// Gets the lists in the workspace, ordered by name.
    /// </summary>
    public IReadOnlyList<WorkspaceEntry> Entries => _lists.Entries;

    /// <summary>
    /// Gets a value indicating whether the workspace holds no list at all.
    /// </summary>
    public bool IsEmpty => _lists.Entries.Count == 0;

    /// <summary>
    /// Gets a value indicating whether there is anything to show.
    /// </summary>
    public bool IsNotEmpty => !IsEmpty;

    /// <summary>
    /// Gets the folder the lists live in. The page shows it, because a workspace the user cannot
    /// find is a workspace they cannot back up.
    /// </summary>
    public string WorkspacePath => _workspace.RootPath;

    private void OnEntriesChanged()
    {
        OnPropertyChanged(nameof(Entries));
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(IsNotEmpty));
        OnPropertyChanged(nameof(WorkspacePath));
    }
}
