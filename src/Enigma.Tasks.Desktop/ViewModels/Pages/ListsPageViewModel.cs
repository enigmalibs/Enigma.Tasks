using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The library: every list there is, and everything that reads or writes a file.
/// </summary>
/// <remarks>
/// This page is the answer to the reason this application exists. In a browser, getting a list in
/// or out means a download folder and a file input; here it means the system's own open and save
/// dialogs, and files you can drop on the window.
/// </remarks>
public sealed class ListsPageViewModel : OverviewPageViewModel
{
    private readonly IListActions _actions;
    private readonly IContentDialogService _dialogs;
    private readonly IShellNavigation _shell;
    private readonly ICatalogActions _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="actions">Everything that changes the workspace.</param>
    /// <param name="dialogs">Asks the user to confirm, to name, or to paste.</param>
    /// <param name="shell">Used to go to the list once one is open.</param>
    /// <param name="picking">Starts a list from a catalog.</param>
    /// <param name="catalogs">Saves a list as a catalog.</param>
    public ListsPageViewModel(
        IActiveListService lists,
        IListActions actions,
        IContentDialogService dialogs,
        IShellNavigation shell,
        IPickSession picking,
        ICatalogActions catalogs)
        : base(lists, actions, dialogs)
    {
        ArgumentNullException.ThrowIfNull(shell);
        ArgumentNullException.ThrowIfNull(picking);
        ArgumentNullException.ThrowIfNull(catalogs);

        _actions = actions;
        _dialogs = dialogs;
        _shell = shell;
        _catalogs = catalogs;

        NewListFromCatalogCommand = new RelayCommand(() => picking.StartNewList(ShellPage.Lists));
        PasteListCommand = new AsyncRelayCommand(OnPasteListAsync);

        Rebuild();
    }

    /// <inheritdoc />
    public override string Title => Strings.ListsTitle;

    /// <inheritdoc />
    public override PhosphorIcon Icon => PhosphorIcon.Cards;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.ListsEmptyTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.ListsEmptyHint;

    /// <inheritdoc />
    public override string NewLabel => Strings.NewList;

    /// <inheritdoc />
    public override RelayCommand NewListFromCatalogCommand { get; }

    /// <inheritdoc />
    public override AsyncRelayCommand PasteListCommand { get; }

    /// <inheritdoc />
    protected override string RenameTitle => Strings.RenameListTitle;

    /// <inheritdoc />
    protected override string DeleteTitle => Strings.ConfirmDeleteListTitle;

    /// <inheritdoc />
    protected override string DeleteMessage(string name, int items) => Messages.ConfirmDeleteList(name, items);

    /// <inheritdoc />
    protected override CardViewModel CreateCard(WorkspaceEntry entry)
        => new ListCardViewModel(entry, this, () => _catalogs.SaveAsCatalogAsync(entry));

    /// <inheritdoc />
    protected override void OnOpened() => _shell.GoTo(ShellPage.Checklist);

    /// <inheritdoc />
    protected override Task OnNewAsync() => ShowAsync(_actions.CreateAsync(Strings.NewListName));

    /// <inheritdoc />
    protected override Task OnImportFileAsync() => ShowAsync(_actions.ImportFromFileAsync());

    /// <inheritdoc />
    protected override async Task OnRefreshAsync()
    {
        // One database: when the lists cannot be read, the catalogs would only say it a second time.
        if (await _actions.RefreshAsync())
        {
            await _catalogs.RefreshAsync();
        }
    }

    private async Task OnPasteListAsync()
    {
        string? text = await Dialogs.PromptTextAsync(
            _dialogs,
            Strings.PasteTitle,
            Strings.PasteHint,
            Strings.PastePlaceholder,
            Strings.Import);

        if (!string.IsNullOrWhiteSpace(text))
        {
            await ShowAsync(_actions.ImportTextAsync(text));
        }
    }

    /// <summary>
    /// Goes to the list an action has opened, if it made one.
    /// </summary>
    /// <param name="adding">The action.</param>
    private async Task ShowAsync(Task<WorkspaceEntry?> adding)
    {
        if (await adding is not null)
        {
            OnOpened();
        }
    }
}
