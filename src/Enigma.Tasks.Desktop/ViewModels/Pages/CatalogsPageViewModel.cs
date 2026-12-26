using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The catalogs: a card each and, once one is opened, that catalog's editor in their place.
/// </summary>
public sealed class CatalogsPageViewModel : OverviewPageViewModel
{
    private readonly ICatalogActions _actions;
    private readonly IPickSession _picking;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalogs the application knows about.</param>
    /// <param name="actions">Everything that adds, changes or removes one.</param>
    /// <param name="dialogs">Asks the user to confirm or to name.</param>
    /// <param name="editor">The open catalog.</param>
    /// <param name="picking">Starts a list from a catalog.</param>
    public CatalogsPageViewModel(
        IActiveCatalogService catalogs,
        ICatalogActions actions,
        IContentDialogService dialogs,
        CatalogEditorViewModel editor,
        IPickSession picking)
        : base(catalogs, actions, dialogs)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(picking);

        _actions = actions;
        _picking = picking;
        Editor = editor;

        Rebuild();
    }

    /// <inheritdoc />
    public override string Title => Strings.CatalogsTitle;

    /// <inheritdoc />
    public override PhosphorIcon Icon => PhosphorIcon.Books;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.CatalogsEmptyTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.CatalogsEmptyHint;

    /// <inheritdoc />
    public override string NewLabel => Strings.NewCatalog;

    /// <summary>Gets the open catalog's editor.</summary>
    public CatalogEditorViewModel Editor { get; }

    /// <summary>Gets a value indicating whether a catalog is open.</summary>
    public bool IsOpen => Current is not null;

    /// <summary>Gets a value indicating whether the page shows the cards.</summary>
    public bool IsBrowsing => !IsOpen;

    /// <inheritdoc />
    protected override string RenameTitle => Strings.RenameCatalog;

    /// <inheritdoc />
    protected override string DeleteTitle => Strings.ConfirmDeleteCatalogTitle;

    /// <inheritdoc />
    protected override string DeleteMessage(string name, int items) => Messages.ConfirmDeleteCatalog(name, items);

    /// <inheritdoc />
    protected override CardViewModel CreateCard(WorkspaceEntry entry)
        => new CatalogCardViewModel(entry, this, () => _picking.StartNewList(ShellPage.Catalogs, entry));

    /// <inheritdoc />
    protected override Task OnNewAsync() => _actions.CreateAsync(Strings.NewCatalogName);

    /// <inheritdoc />
    protected override void RefreshCards()
    {
        base.RefreshCards();

        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(IsBrowsing));
    }
}
