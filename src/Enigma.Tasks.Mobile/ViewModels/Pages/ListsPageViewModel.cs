using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Icons.Phosphor;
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
    private readonly IListCatalogActions _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">The lists, and what can be done to them.</param>
    /// <param name="catalogs">What links the lists with the catalogs.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="navigation">Opens a list's checklist.</param>
    public ListsPageViewModel(
        ListTools tools,
        IListCatalogActions catalogs,
        IDialogService dialogs,
        INavigationService navigation)
        : base(tools, dialogs, navigation)
    {
        ArgumentNullException.ThrowIfNull(catalogs);

        _catalogs = catalogs;
        NewListFromCatalogCommand = new AsyncRelayCommand(_catalogs.NewListFromCatalogAsync);

        Sync();
    }

    /// <inheritdoc />
    public override string Title => Strings.ListsHeader;

    /// <inheritdoc />
    public override PhosphorIcon Icon => PhosphorIcon.ListChecks;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.NoListsTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.NoListsHint;

    /// <inheritdoc />
    public override string NewLabel => Strings.NewList;

    /// <inheritdoc />
    public override string ImportLabel => Strings.Import;

    /// <inheritdoc />
    public override AsyncRelayCommand NewListFromCatalogCommand { get; }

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
        => new ListCardViewModel(entry, this, token => _catalogs.SaveAsCatalogAsync(entry, token));
}
