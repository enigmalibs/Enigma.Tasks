using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IPickSession"/>, over the shell's navigation and the lists.
/// </summary>
public sealed class PickSession : IPickSession
{
    private readonly IShellNavigation _shell;
    private readonly ListTools _lists;
    private readonly CatalogOperations _operations;
    private ShellPage _returnTo = ShellPage.Lists;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="shell">Shows the pick page, and what comes after it.</param>
    /// <param name="lists">Where the picked items go.</param>
    /// <param name="operations">The rules a new list is made of a catalog by.</param>
    public PickSession(IShellNavigation shell, ListTools lists, CatalogOperations operations)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(operations);

        _shell = shell;
        _lists = lists;
        _operations = operations;
    }

    /// <inheritdoc />
    public event EventHandler? Started;

    /// <inheritdoc />
    public WorkspaceEntry? Catalog { get; private set; }

    /// <inheritdoc />
    public WorkspaceEntry? Target { get; private set; }

    /// <inheritdoc />
    public void StartNewList(ShellPage returnTo, WorkspaceEntry? catalog = null)
        => Begin(returnTo, catalog, target: null);

    /// <inheritdoc />
    public void StartAddTo(WorkspaceEntry target)
    {
        ArgumentNullException.ThrowIfNull(target);
        Begin(ShellPage.Checklist, catalog: null, target);
    }

    /// <inheritdoc />
    public void Cancel() => _shell.GoTo(_returnTo);

    /// <inheritdoc />
    public async Task ConfirmAsync(
        WorkspaceEntry catalog,
        IReadOnlySet<string> pickedItemIds,
        string? name,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(pickedItemIds);

        if (Target is { } target)
        {
            // The editor works on the open list, and a file dropped on the window may have opened another.
            if (!ReferenceEquals(_lists.Entries.Current, target))
            {
                _lists.Entries.Open(target);
            }

            _lists.Editor.AddFromCatalog(catalog.List, pickedItemIds);
        }
        else if (await _lists.Actions.AddAsync(
            _operations.CreateFromCatalog(catalog.List, pickedItemIds, name),
            cancellationToken: cancellationToken) is null)
        {
            return;
        }

        _shell.GoTo(ShellPage.Checklist);
    }

    private void Begin(ShellPage returnTo, WorkspaceEntry? catalog, WorkspaceEntry? target)
    {
        _returnTo = returnTo;
        Catalog = catalog;
        Target = target;

        Started?.Invoke(this, EventArgs.Empty);
        _shell.GoTo(ShellPage.PickItems);
    }
}
