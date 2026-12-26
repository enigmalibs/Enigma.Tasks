using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// Backs the Checklist page: the open list, which is ticked, and edited when the user asks for it.
/// </summary>
public sealed class ChecklistPageViewModel : ListPageViewModel
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about, and the open one.</param>
    /// <param name="editor">Changes the open list.</param>
    /// <param name="actions">Renames and exports the list, and adds items from a catalog.</param>
    /// <param name="dialogs">Asks for names and confirmations.</param>
    /// <param name="settings">Remembers which cards are folded.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public ChecklistPageViewModel(
        IActiveListService lists,
        IListEditor editor,
        IListCatalogActions actions,
        IDialogService dialogs,
        ISettingsService settings,
        BackgroundTasks background)
        : base(lists, editor, actions, dialogs, settings, background)
    {
        AddFromCatalogCommand = new AsyncRelayCommand(() => WithOpenedAsync(actions.AddFromCatalogAsync));

        Open();
    }

    /// <inheritdoc />
    public override bool CanTick => true;

    /// <inheritdoc />
    public override AsyncRelayCommand AddFromCatalogCommand { get; }

    /// <inheritdoc />
    public override string RenameLabel => Strings.RenameListTitle;

    /// <inheritdoc />
    public override string EmptyTitle => Strings.EmptyListTitle;

    /// <inheritdoc />
    public override string EmptyHint => Strings.EmptyListHint;

    /// <inheritdoc />
    protected override string NamePlaceholder => Strings.ListNamePlaceholder;
}
