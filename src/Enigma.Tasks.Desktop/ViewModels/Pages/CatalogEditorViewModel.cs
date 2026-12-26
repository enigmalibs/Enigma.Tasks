using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The open catalog: the checklist's cards, always in edit mode, with nothing to tick.
/// </summary>
public sealed class CatalogEditorViewModel : ChecklistPageViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">The catalogs the application knows about.</param>
    /// <param name="settings">Remembers the folded cards.</param>
    /// <param name="editor">Changes the catalog's structure, and remembers the last deletion.</param>
    /// <param name="dialogs">Asks before a deletion that cannot be seen at a glance.</param>
    /// <param name="actions">Renames the catalog.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public CatalogEditorViewModel(
        IActiveCatalogService catalogs,
        ISettingsService settings,
        ICatalogEditor editor,
        IContentDialogService dialogs,
        ICatalogActions actions,
        BackgroundTasks background)
        : base(catalogs, settings, editor, dialogs, actions, background, canTick: false)
        => BackCommand = new AsyncRelayCommand(() => catalogs.OpenAsync(null));

    /// <inheritdoc />
    public override string RenameLabel => Strings.RenameCatalog;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.EmptyCatalogTitle;

    /// <inheritdoc />
    public override AsyncRelayCommand BackCommand { get; }
}
