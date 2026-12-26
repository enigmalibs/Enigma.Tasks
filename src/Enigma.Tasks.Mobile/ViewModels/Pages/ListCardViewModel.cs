using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One list on the Lists page: its name, how far through it the user is, and what can be done to it.
/// </summary>
/// <remarks>
/// The card carries its own commands, delegating to the page: a card's menu is a flyout, which lives
/// outside the visual tree, where a binding cannot climb to the page's DataContext.
/// </remarks>
public sealed class ListCardViewModel : ObservableObject
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The list this card shows.</param>
    /// <param name="page">The page whose commands the card's own commands run.</param>
    public ListCardViewModel(WorkspaceEntry entry, ListsPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;
        OpenCommand = new AsyncRelayCommand(() => page.OpenAsync(this));
        RenameCommand = new AsyncRelayCommand(() => page.RenameAsync(this));
        DuplicateCommand = new AsyncRelayCommand(() => page.DuplicateAsync(this));
        SaveAsCatalogCommand = new AsyncRelayCommand(() => page.SaveAsCatalogAsync(this));
        ShareCommand = new AsyncRelayCommand(() => page.ShareAsync(this));
        StopSharingCommand = new AsyncRelayCommand(() => page.StopSharingAsync(this));
        ExportCommand = new AsyncRelayCommand(() => page.ExportAsync(this));
        MoveUpCommand = new RelayCommand(() => page.Move(this, -1));
        MoveDownCommand = new RelayCommand(() => page.Move(this, 1));
        DeleteCommand = new AsyncRelayCommand(() => page.DeleteAsync(this));

        Refresh();
    }

    /// <summary>
    /// Gets the list this card shows.
    /// </summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>
    /// Gets the list's name.
    /// </summary>
    public string Name
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(ActionsLabel));
            }
        }
    } = string.Empty;

    /// <summary>
    /// Gets the accessible name of the card's menu button.
    /// </summary>
    public string ActionsLabel => string.Format(CultureInfo.CurrentCulture, Strings.ListActionsFor, Name);

    /// <summary>
    /// Gets the progress as text — "80 / 94".
    /// </summary>
    public string ProgressText { get; private set => SetProperty(ref field, value); } = string.Empty;

    /// <summary>
    /// Gets the ticked share as a percentage, for the progress bar.
    /// </summary>
    public double Percent { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether every item is ticked.
    /// </summary>
    public bool IsComplete { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets a value indicating whether the list is one's own, rather than shared by somebody else.
    /// </summary>
    public bool IsOwner
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(DeleteLabel));
            }
        }
    }

    /// <summary>
    /// Gets a value indicating whether there is anybody to take the list back from.
    /// </summary>
    public bool CanStopSharing { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets who else has the list, or who shared it; empty for a list nobody else has.
    /// </summary>
    public string SharingText => FormatSharing(Entry.Sharing);

    /// <summary>
    /// Gets a value indicating whether <see cref="SharingText"/> says anything.
    /// </summary>
    public bool HasSharingText { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets what removing the list is called: somebody else's is only left.
    /// </summary>
    public string DeleteLabel => IsOwner ? Strings.Delete : Strings.Leave;

    /// <summary>
    /// Gets the command that opens the list.
    /// </summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>
    /// Gets the command that renames the list.
    /// </summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Gets the command that duplicates the list.
    /// </summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>
    /// Gets the command that copies the list into a new catalog, ticks dropped.
    /// </summary>
    public AsyncRelayCommand SaveAsCatalogCommand { get; }

    /// <summary>
    /// Gets the command that shares the list with somebody.
    /// </summary>
    public AsyncRelayCommand ShareCommand { get; }

    /// <summary>
    /// Gets the command that takes the list back from everybody, after asking.
    /// </summary>
    public AsyncRelayCommand StopSharingCommand { get; }

    /// <summary>
    /// Gets the command that exports the list as a JSON file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Gets the command that moves the list up.
    /// </summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Gets the command that moves the list down.
    /// </summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Gets the command that deletes the list, or leaves it when it is somebody else's, after asking.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Re-reads the list — after it was renamed, ticked, edited or shared.
    /// </summary>
    public void Refresh()
    {
        ListProgress progress = ListProgress.Of(Entry.List);

        Name = Entry.List.Name;
        ProgressText = string.Create(CultureInfo.CurrentCulture, $"{progress.Done} / {progress.Total}");
        Percent = progress.Ratio * 100d;
        IsComplete = progress.IsComplete;

        ListSharing sharing = Entry.Sharing;
        IsOwner = sharing.IsOwner;
        CanStopSharing = sharing.IsOwner && sharing.IsShared;
        HasSharingText = SharingText.Length > 0;
        OnPropertyChanged(nameof(SharingText));
    }

    /// <summary>
    /// Says who else has a list or a catalog, or who shared it.
    /// </summary>
    /// <param name="sharing">Who has it.</param>
    /// <returns>The caption; empty when it is one's own and nobody else has it.</returns>
    internal static string FormatSharing(ListSharing sharing)
        => !sharing.IsOwner ? string.Format(CultureInfo.CurrentCulture, Strings.SharedByCaption, sharing.OwnerName)
            : sharing.IsShared ? string.Format(CultureInfo.CurrentCulture, Strings.SharedWithCaption, string.Join(", ", sharing.Members))
            : string.Empty;
}
