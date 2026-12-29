using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One list or one catalog, as its overview page shows it: what it is called, what is in it, who else has it,
/// and everything that can be done to it.
/// </summary>
public abstract class CardViewModel : ViewModelBase
{
    private readonly OverviewPageViewModel _page;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">What this card stands for.</param>
    /// <param name="page">The page it is on, which does the work.</param>
    protected CardViewModel(WorkspaceEntry entry, OverviewPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;
        _page = page;

        OpenCommand = new RelayCommand(() => _page.Open(this));
        RenameCommand = new AsyncRelayCommand(token => _page.RenameAsync(this, token));
        DuplicateCommand = new AsyncRelayCommand(token => _page.DuplicateAsync(this, token));
        ExportJsonCommand = new AsyncRelayCommand(token => _page.ExportAsync(this, ListFormat.Json, token));
        ExportMarkdownCommand = new AsyncRelayCommand(token => _page.ExportAsync(this, ListFormat.Markdown, token));
        ShareCommand = new AsyncRelayCommand(token => _page.ShareAsync(this, token));
        StopSharingCommand = new AsyncRelayCommand(token => _page.StopSharingAsync(this, token));
        DeleteCommand = new AsyncRelayCommand(token => _page.DeleteAsync(this, token));
    }

    /// <summary>Gets what this card stands for.</summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>Gets its name.</summary>
    public string Name => Entry.List.Name;

    /// <summary>Gets the accessible name of the card's menu button.</summary>
    public abstract string ActionsLabel { get; }

    /// <summary>Gets how it is made up: so many categories, so many items.</summary>
    public string Composition
        => Messages.Composition(Entry.List.Categories.Count, Progress.Total);

    /// <summary>
    /// Gets a value indicating whether its items can be ticked, so that there is a progress to show.
    /// </summary>
    public virtual bool CanTick => false;

    /// <summary>Gets the "12 / 94" of ticked items.</summary>
    public string ProgressText => Messages.Progress(Progress.Done, Progress.Total);

    /// <summary>Gets the ticked share, as a percentage for the progress bar.</summary>
    public double ProgressPercent => Progress.Ratio * 100d;

    /// <summary>Gets a value indicating whether this is the one currently open.</summary>
    public bool IsOpen => ReferenceEquals(_page.Current, Entry);

    /// <summary>
    /// Gets a value indicating whether it is one's own, rather than shared by somebody else.
    /// </summary>
    public bool IsOwner => Entry.Sharing.IsOwner;

    /// <summary>Gets a value indicating whether there is anybody to take it back from.</summary>
    public bool CanStopSharing => IsOwner && Entry.Sharing.IsShared;

    /// <summary>Gets who else has it, or who shared it; empty when nobody else has it.</summary>
    public string SharingText => Messages.SharingCaption(Entry.Sharing);

    /// <summary>Gets a value indicating whether <see cref="SharingText"/> says anything.</summary>
    public bool HasSharingText => SharingText.Length > 0;

    /// <summary>Gets what removing it is called: somebody else's is only left.</summary>
    public string DeleteLabel => IsOwner ? Strings.Delete : Strings.Leave;

    /// <summary>Gets the command that opens it.</summary>
    public RelayCommand OpenCommand { get; }

    /// <summary>
    /// Gets the command that picks a new list's items in it; <see langword="null"/> for what is a list already.
    /// </summary>
    public virtual RelayCommand? NewListCommand => null;

    /// <summary>
    /// Gets the command that copies it into a new catalog; <see langword="null"/> for what is a catalog already.
    /// </summary>
    public virtual AsyncRelayCommand? SaveAsCatalogCommand => null;

    /// <summary>Gets the command that renames it.</summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>Gets the command that copies it.</summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>Gets the command that writes it out as JSON.</summary>
    public AsyncRelayCommand ExportJsonCommand { get; }

    /// <summary>Gets the command that writes it out as Markdown.</summary>
    public AsyncRelayCommand ExportMarkdownCommand { get; }

    /// <summary>Gets the command that shares it with somebody.</summary>
    public AsyncRelayCommand ShareCommand { get; }

    /// <summary>Gets the command that takes it back from everybody, after asking.</summary>
    public AsyncRelayCommand StopSharingCommand { get; }

    /// <summary>
    /// Gets the command that deletes it, or leaves it when it is somebody else's, after asking.
    /// </summary>
    public AsyncRelayCommand DeleteCommand { get; }

    private ListProgress Progress => ListProgress.Of(Entry.List);

    /// <summary>
    /// Raises the property changes for everything that can change without the card being
    /// rebuilt: the name after a rename, the counts after an edit, the highlight after another
    /// one is opened, who has it after it was shared.
    /// </summary>
    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Composition));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsOpen));
        OnPropertyChanged(nameof(IsOwner));
        OnPropertyChanged(nameof(CanStopSharing));
        OnPropertyChanged(nameof(SharingText));
        OnPropertyChanged(nameof(HasSharingText));
        OnPropertyChanged(nameof(DeleteLabel));
    }
}
