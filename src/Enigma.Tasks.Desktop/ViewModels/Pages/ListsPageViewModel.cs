using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The lists: a card each, everything that reads or writes a file and, once one is opened, that list in the
/// cards' place.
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
    private readonly IListCatalogActions _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">The lists, and what can be done to them.</param>
    /// <param name="catalogs">What links the lists with the catalogs.</param>
    /// <param name="dialogs">Asks the user to confirm, to name, or to paste.</param>
    /// <param name="editor">The open list.</param>
    public ListsPageViewModel(
        ListTools tools,
        IListCatalogActions catalogs,
        IContentDialogService dialogs,
        ChecklistPageViewModel editor)
        : base(tools, dialogs)
    {
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(editor);

        _actions = tools.Actions;
        _catalogs = catalogs;
        _dialogs = dialogs;
        Editor = editor;

        NewListFromCatalogCommand = new RelayCommand(_catalogs.NewListFromCatalog);
        PasteListCommand = new AsyncRelayCommand(OnPasteListAsync);

        Sync();
    }

    /// <inheritdoc />
    public override string Title => Strings.ListsTitle;

    /// <inheritdoc />
    public override PhosphorIcon Icon => PhosphorIcon.ListChecks;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.ListsEmptyTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.ListsEmptyHint;

    /// <inheritdoc />
    public override string NewLabel => Strings.NewList;

    /// <summary>Gets the open list, ticked off and edited.</summary>
    public ChecklistPageViewModel Editor { get; }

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
    protected override Task OnNewAsync(CancellationToken cancellationToken)
        => _actions.CreateAsync(Strings.NewListName, cancellationToken);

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
            await _actions.ImportTextAsync(text, cancellationToken);
        }
    }
}
