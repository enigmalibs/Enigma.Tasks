using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Resources;

namespace Enigma.Tasks.Mobile.ViewModels.Pages;

/// <summary>
/// One list or one catalog on its overview page: its name, what it holds, who else has it, and what can be
/// done to it.
/// </summary>
/// <remarks>
/// The card carries its own commands, delegating to the page: a card's menu is a flyout, which lives
/// outside the visual tree, where a binding cannot climb to the page's DataContext.
/// </remarks>
public abstract class CardViewModel : ObservableObject
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">What this card shows.</param>
    /// <param name="page">The page whose commands the card's own commands run.</param>
    protected CardViewModel(WorkspaceEntry entry, OverviewPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;
        OpenCommand = new AsyncRelayCommand(token => page.OpenAsync(this, token));
        RenameCommand = new AsyncRelayCommand(token => page.RenameAsync(this, token));
        DuplicateCommand = new AsyncRelayCommand(token => page.DuplicateAsync(this, token));
        ShareCommand = new AsyncRelayCommand(token => page.ShareAsync(this, token));
        StopSharingCommand = new AsyncRelayCommand(token => page.StopSharingAsync(this, token));
        ExportCommand = new AsyncRelayCommand(token => page.ExportAsync(this, token));
        MoveUpCommand = new RelayCommand(() => page.Move(this, -1));
        MoveDownCommand = new RelayCommand(() => page.Move(this, 1));
        DeleteCommand = new AsyncRelayCommand(token => page.DeleteAsync(this, token));

        Refresh();
    }

    /// <summary>
    /// Gets what this card shows.
    /// </summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>
    /// Gets its name.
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
    public string ActionsLabel => string.Format(CultureInfo.CurrentCulture, Strings.ActionsFor, Name);

    /// <summary>
    /// Gets what it holds, in a few characters: "80 / 94" for a list, "84 items" for a catalog.
    /// </summary>
    public abstract string DetailText { get; }

    /// <summary>
    /// Gets a value indicating whether its items can be ticked, so that there is a progress to show.
    /// </summary>
    public virtual bool CanTick => false;

    /// <summary>
    /// Gets the ticked share as a percentage, for the progress bar.
    /// </summary>
    public double Percent => Progress.Ratio * 100d;

    /// <summary>
    /// Gets a value indicating whether every item is ticked.
    /// </summary>
    public bool IsComplete => Progress.IsComplete;

    /// <summary>
    /// Gets a value indicating whether it is one's own, rather than shared by somebody else.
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
    /// Gets a value indicating whether there is anybody to take it back from.
    /// </summary>
    public bool CanStopSharing { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets who else has it, or who shared it; empty when nobody else has it.
    /// </summary>
    public string SharingText => FormatSharing(Entry.Sharing);

    /// <summary>
    /// Gets a value indicating whether <see cref="SharingText"/> says anything.
    /// </summary>
    public bool HasSharingText { get; private set => SetProperty(ref field, value); }

    /// <summary>
    /// Gets what removing it is called: somebody else's is only left.
    /// </summary>
    public string DeleteLabel => IsOwner ? Strings.Delete : Strings.Leave;

    /// <summary>
    /// Gets the command that opens it.
    /// </summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>
    /// Gets the command that asks for a new name and gives it.
    /// </summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>
    /// Gets the command that makes a copy.
    /// </summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>
    /// Gets the command that shares it with somebody.
    /// </summary>
    public AsyncRelayCommand ShareCommand { get; }

    /// <summary>
    /// Gets the command that takes it back from everybody, after asking.
    /// </summary>
    public AsyncRelayCommand StopSharingCommand { get; }

    /// <summary>
    /// Gets the command that exports it as a JSON file.
    /// </summary>
    public AsyncRelayCommand ExportCommand { get; }

    /// <summary>
    /// Gets the command that moves it up by one.
    /// </summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>
    /// Gets the command that moves it down by one.
    /// </summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>
    /// Gets the command that deletes it, or leaves it when it is somebody else's, after asking.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Gets the command that copies it into a new catalog, ticks dropped; <see langword="null"/> for what is
    /// a catalog already.
    /// </summary>
    public virtual AsyncRelayCommand? SaveAsCatalogCommand => null;

    /// <summary>
    /// Gets how many of its items are ticked.
    /// </summary>
    protected ListProgress Progress => ListProgress.Of(Entry.List);

    /// <summary>
    /// Re-reads what the card shows, after it was renamed, ticked, edited or shared.
    /// </summary>
    public void Refresh()
    {
        Name = Entry.List.Name;
        OnPropertyChanged(nameof(DetailText));
        OnPropertyChanged(nameof(Percent));
        OnPropertyChanged(nameof(IsComplete));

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
