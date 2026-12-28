using CommunityToolkit.Mvvm.Input;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// The open catalog: the checklist's cards, always in edit mode, with nothing to tick.
/// </summary>
public sealed class CatalogEditorViewModel : ChecklistPageViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="tools">Which catalog is open, and what changes it.</param>
    /// <param name="settings">Remembers the folded cards.</param>
    /// <param name="dialogs">Asks before a deletion that cannot be seen at a glance.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public CatalogEditorViewModel(
        CatalogTools tools,
        ISettingsService settings,
        IContentDialogService dialogs,
        BackgroundTasks background)
        : base(tools, settings, dialogs, background, canTick: false)
        => BackCommand = new RelayCommand(() => tools.Entries.Open(null));

    /// <inheritdoc />
    public override string RenameLabel => Strings.RenameCatalog;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.EmptyCatalogTitle;

    /// <inheritdoc />
    public override RelayCommand BackCommand { get; }
}
