using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Phosphor;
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
    private readonly IListCatalogActions _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">The lists, and what can be done to them.</param>
    /// <param name="catalogs">What links the lists with the catalogs.</param>
    /// <param name="dialogs">Asks the user to confirm, to name, or to paste.</param>
    /// <param name="shell">Used to go to the list once one is open.</param>
    public ListsPageViewModel(
        ListTools tools,
        IListCatalogActions catalogs,
        IContentDialogService dialogs,
        IShellNavigation shell)
        : base(tools, dialogs)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(shell);

        _actions = tools.Actions;
        _catalogs = catalogs;
        _dialogs = dialogs;
        _shell = shell;

        NewListFromCatalogCommand = new RelayCommand(_catalogs.NewListFromCatalog);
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
        => new ListCardViewModel(entry, this, token => _catalogs.SaveAsCatalogAsync(entry, token));

    /// <inheritdoc />
    protected override void OnOpened() => _shell.GoTo(ShellPage.Checklist);

    /// <inheritdoc />
    protected override Task OnNewAsync(CancellationToken cancellationToken)
        => ShowAsync(_actions.CreateAsync(Strings.NewListName, cancellationToken));

    /// <inheritdoc />
    protected override Task OnImportFileAsync(CancellationToken cancellationToken)
        => ShowAsync(_actions.ImportFromFileAsync(cancellationToken));

    /// <inheritdoc />
    protected override async Task OnRefreshAsync(CancellationToken cancellationToken)
    {
        // One database: when the lists cannot be read, the catalogs would only say it a second time.
        if (await _actions.RefreshAsync(cancellationToken))
        {
            await _catalogs.RefreshCatalogsAsync(cancellationToken);
        }
    }

    private async Task OnPasteListAsync(CancellationToken cancellationToken)
    {
        string? text = await Dialogs.PromptTextAsync(
            _dialogs,
            Strings.PasteTitle,
            Strings.PasteHint,
            Strings.PastePlaceholder,
            Strings.Import,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(text))
        {
            await ShowAsync(_actions.ImportTextAsync(text, cancellationToken));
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
