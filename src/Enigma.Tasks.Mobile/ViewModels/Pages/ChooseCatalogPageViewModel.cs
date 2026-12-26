using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// The catalog chooser: one card per catalog to pick items from, or a way to the Catalogs page when
/// there is none yet.
/// </summary>
public sealed class ChooseCatalogPageViewModel : ObservableObject
{
    private readonly IActiveCatalogService _catalogs;
    private readonly IPickSession _session;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalogs to choose from.</param>
    /// <param name="session">The pick session a choice moves on.</param>
    /// <param name="navigation">Opens the Catalogs page from the empty state.</param>
    public ChooseCatalogPageViewModel(IActiveCatalogService catalogs, IPickSession session, INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(navigation);

        _catalogs = catalogs;
        _session = session;

        OpenCatalogsCommand = new AsyncRelayCommand(() => navigation.PushAsync(ShellPage.Catalogs));

        _catalogs.EntriesChanged += (_, _) => Rebuild();
        _catalogs.Touched += (_, entry) => Cards.FirstOrDefault(card => ReferenceEquals(card.Entry, entry))?.Refresh();

        Rebuild();
    }

    /// <summary>
    /// Gets one card per catalog, in the order of the Catalogs page.
    /// </summary>
    public ObservableCollection<CatalogChoiceViewModel> Cards { get; } = [];

    /// <summary>
    /// Gets whether there is no catalog to choose, which shows the empty state.
    /// </summary>
    public bool IsEmpty { get; private set => SetProperty(ref field, value); } = true;

    /// <summary>
    /// Gets the command that opens the Catalogs page, to make one.
    /// </summary>
    public AsyncRelayCommand OpenCatalogsCommand { get; }

    private void Rebuild()
    {
        Cards.Clear();

        foreach (WorkspaceEntry entry in _catalogs.Entries)
        {
            Cards.Add(new CatalogChoiceViewModel(entry, _session));
        }

        IsEmpty = Cards.Count == 0;
    }
}
