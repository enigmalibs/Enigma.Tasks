using System;
using System.Threading.Tasks;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IPickSession"/>.
/// </summary>
public sealed class PickSession : IPickSession
{
    /// <summary>
    /// The pages a session shows above where it started: the chooser and the picker.
    /// </summary>
    private const int SessionPages = 2;

    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="navigation">Shows the chooser and the picker, and leaves them.</param>
    public PickSession(INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);
        _navigation = navigation;
    }

    /// <inheritdoc />
    public PickMode Mode { get; private set; }

    /// <inheritdoc />
    public WorkspaceEntry? Catalog { get; private set; }

    /// <inheritdoc />
    public WorkspaceEntry? Target { get; private set; }

    /// <inheritdoc />
    public event EventHandler? CatalogChosen;

    /// <inheritdoc />
    public Task StartNewListAsync() => StartAsync(PickMode.NewList, null);

    /// <inheritdoc />
    public Task StartAddToListAsync(WorkspaceEntry list)
    {
        ArgumentNullException.ThrowIfNull(list);

        return StartAsync(PickMode.AddToList, list);
    }

    /// <inheritdoc />
    public Task ChooseAsync(WorkspaceEntry catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);

        Catalog = catalog;
        CatalogChosen?.Invoke(this, EventArgs.Empty);

        return _navigation.PushAsync(ShellPage.PickItems);
    }

    /// <inheritdoc />
    /// <remarks>
    /// A new list's Checklist page replaces everything above the Lists page; when adding, the
    /// Checklist page the session started from is still under the chooser, so it goes back to it.
    /// </remarks>
    public Task FinishAsync() => Mode == PickMode.AddToList
        ? _navigation.GoBackAsync(ShellTab.Lists, SessionPages)
        : _navigation.ResetToAsync(ShellPage.Checklist);

    private Task StartAsync(PickMode mode, WorkspaceEntry? target)
    {
        Mode = mode;
        Target = target;
        Catalog = null;

        return _navigation.PushAsync(ShellPage.ChooseCatalog);
    }
}
