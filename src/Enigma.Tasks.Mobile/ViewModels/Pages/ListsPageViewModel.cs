using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Lists page: every list on the phone, with its progress, and what links them with the catalogs.
/// </summary>
public sealed class ListsPageViewModel : OverviewPageViewModel
{
    private readonly IListCatalogActions _actions;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="actions">Creates, copies, renames and deletes lists, and links them with the catalogs.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="navigation">Opens a list's checklist.</param>
    public ListsPageViewModel(
        IActiveListService lists,
        IListCatalogActions actions,
        IDialogService dialogs,
        INavigationService navigation)
        : base(lists, actions, dialogs, navigation)
    {
        _actions = actions;
        NewListFromCatalogCommand = new AsyncRelayCommand(_actions.NewListFromCatalogAsync);

        Sync();
    }

    /// <summary>
    /// Gets the command that builds a new list from the items picked in a catalog.
    /// </summary>
    public AsyncRelayCommand NewListFromCatalogCommand { get; }

    /// <inheritdoc />
    protected override string NewTitle => Strings.NewList;

    /// <inheritdoc />
    protected override string RenameTitle => Strings.RenameListTitle;

    /// <inheritdoc />
    protected override string NamePlaceholder => Strings.ListNamePlaceholder;

    /// <inheritdoc />
    protected override string DeleteMessage => Strings.DeleteListMessage;

    /// <inheritdoc />
    protected override ShellPage OpenedPage => ShellPage.Checklist;

    /// <inheritdoc />
    protected override CardViewModel CreateCard(WorkspaceEntry entry)
        => new ListCardViewModel(entry, this, () => _actions.SaveAsCatalogAsync(entry));
}
