using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One list, as the library page shows it: what it is called, what is in it, how far through it
/// is, and everything that can be done to it.
/// </summary>
public sealed class ListCardViewModel : ViewModelBase
{
    private readonly ListsPageViewModel _page;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="entry">The list this card stands for.</param>
    /// <param name="page">The page whose commands the card's buttons run.</param>
    public ListCardViewModel(WorkspaceEntry entry, ListsPageViewModel page)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(page);

        Entry = entry;
        _page = page;

        OpenCommand = new AsyncRelayCommand(() => _page.OpenAsync(this));
        DuplicateCommand = new AsyncRelayCommand(() => _page.DuplicateAsync(this));
        SaveAsCatalogCommand = new AsyncRelayCommand(() => _page.SaveAsCatalogAsync(this));
        RenameCommand = new AsyncRelayCommand(() => _page.RenameAsync(this));
        ExportJsonCommand = new AsyncRelayCommand(() => _page.ExportAsync(this, ListFormat.Json));
        ExportMarkdownCommand = new AsyncRelayCommand(() => _page.ExportAsync(this, ListFormat.Markdown));
        ShareCommand = new AsyncRelayCommand(() => _page.ShareAsync(this));
        StopSharingCommand = new AsyncRelayCommand(() => _page.StopSharingAsync(this));
        DeleteCommand = new AsyncRelayCommand(() => _page.DeleteAsync(this));
    }

    /// <summary>
    /// Gets the list this card stands for.
    /// </summary>
    public WorkspaceEntry Entry { get; }

    /// <summary>
    /// Gets the list's name.
    /// </summary>
    public string Name => Entry.List.Name;

    /// <summary>
    /// Gets how the list is made up: so many categories, so many items.
    /// </summary>
    public string Composition
        => Messages.Composition(Entry.List.Categories.Count, ListProgress.Of(Entry.List).Total);

    /// <summary>
    /// Gets the "12 / 94" of ticked items.
    /// </summary>
    public string ProgressText
    {
        get
        {
            ListProgress progress = ListProgress.Of(Entry.List);

            return Messages.Progress(progress.Done, progress.Total);
        }
    }

    /// <summary>
    /// Gets the ticked share, as a percentage for the progress bar.
    /// </summary>
    public double ProgressPercent => ListProgress.Of(Entry.List).Ratio * 100d;

    /// <summary>
    /// Gets a value indicating whether this is the list currently open.
    /// </summary>
    public bool IsOpen => ReferenceEquals(_page.Current, Entry);

    /// <summary>
    /// Gets a value indicating whether the list is one's own, rather than shared by somebody else.
    /// </summary>
    public bool IsOwner => Entry.Sharing.IsOwner;

    /// <summary>
    /// Gets a value indicating whether there is anybody to take the list back from.
    /// </summary>
    public bool CanStopSharing => IsOwner && Entry.Sharing.IsShared;

    /// <summary>
    /// Gets who else has the list, or who shared it; empty for a list nobody else has.
    /// </summary>
    public string SharingText
        => !IsOwner ? Messages.SharedByCaption(Entry.Sharing.OwnerName)
            : CanStopSharing ? Messages.SharedWithCaption(Entry.Sharing.Members)
            : string.Empty;

    /// <summary>
    /// Gets a value indicating whether <see cref="SharingText"/> says anything.
    /// </summary>
    public bool HasSharingText => SharingText.Length > 0;

    /// <summary>
    /// Gets what removing the list is called: somebody else's is only left.
    /// </summary>
    public string DeleteLabel => IsOwner ? Strings.Delete : Strings.Leave;

    /// <summary>Gets the command that opens this list.</summary>
    public AsyncRelayCommand OpenCommand { get; }

    /// <summary>Gets the command that copies this list.</summary>
    public AsyncRelayCommand DuplicateCommand { get; }

    /// <summary>Gets the command that copies this list into a new catalog.</summary>
    public AsyncRelayCommand SaveAsCatalogCommand { get; }

    /// <summary>Gets the command that renames this list.</summary>
    public AsyncRelayCommand RenameCommand { get; }

    /// <summary>Gets the command that writes this list out as JSON.</summary>
    public AsyncRelayCommand ExportJsonCommand { get; }

    /// <summary>Gets the command that writes this list out as Markdown.</summary>
    public AsyncRelayCommand ExportMarkdownCommand { get; }

    /// <summary>Gets the command that shares this list with somebody.</summary>
    public AsyncRelayCommand ShareCommand { get; }

    /// <summary>Gets the command that takes this list back from everybody.</summary>
    public AsyncRelayCommand StopSharingCommand { get; }

    /// <summary>Gets the command that deletes this list, or leaves it when it is somebody else's.</summary>
    public AsyncRelayCommand DeleteCommand { get; }

    /// <summary>
    /// Raises the property changes for everything that can change without the card being
    /// rebuilt: the name after a rename, the counts after an edit, the highlight after another
    /// list is opened, who has it after it was shared.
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
