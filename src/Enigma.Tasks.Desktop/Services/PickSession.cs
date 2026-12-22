using System;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IPickSession"/>, over the shell's navigation.
/// </summary>
public sealed class PickSession : IPickSession
{
    private readonly IShellNavigation _shell;
    private ShellPage _returnTo = ShellPage.Lists;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="shell">Shows the pick page, and what comes after it.</param>
    public PickSession(IShellNavigation shell)
    {
        ArgumentNullException.ThrowIfNull(shell);
        _shell = shell;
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
    public void Finish() => _shell.GoTo(ShellPage.Checklist);

    private void Begin(ShellPage returnTo, WorkspaceEntry? catalog, WorkspaceEntry? target)
    {
        _returnTo = returnTo;
        Catalog = catalog;
        Target = target;

        Started?.Invoke(this, EventArgs.Empty);
        _shell.GoTo(ShellPage.PickItems);
    }
}
