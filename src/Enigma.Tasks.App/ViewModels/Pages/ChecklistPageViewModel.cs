using System;
using Enigma.Tasks.App.Resources;
using Enigma.Tasks.App.Services;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// The open list: its name, how far through it is, and — from PHASE07 — its categories.
/// </summary>
public sealed class ChecklistPageViewModel : PageViewModelBase
{
    private readonly IActiveListService _lists;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    public ChecklistPageViewModel(IActiveListService lists)
    {
        ArgumentNullException.ThrowIfNull(lists);

        _lists = lists;
        _lists.CurrentChanged += (_, _) => OnCurrentChanged();
    }

    /// <summary>
    /// Gets a value indicating whether a list is open.
    /// </summary>
    public bool HasList => _lists.Current is not null;

    /// <summary>
    /// Gets a value indicating whether the page shows its empty state.
    /// </summary>
    public bool HasNoList => !HasList;

    /// <summary>
    /// Gets the open list's name, or the empty state's title.
    /// </summary>
    public string Title => _lists.Current?.List.Name ?? Strings.NoListTitle;

    /// <summary>
    /// Gets how far through the open list is.
    /// </summary>
    public ListProgress Progress => _lists.Current is { } entry ? ListProgress.Of(entry.List) : default;

    /// <summary>
    /// Gets the progress as the "12 / 94" the header shows.
    /// </summary>
    public string ProgressText => $"{Progress.Done} / {Progress.Total}";

    /// <summary>
    /// Called when a different list is opened.
    /// </summary>
    private void OnCurrentChanged()
    {
        OnPropertyChanged(nameof(HasList));
        OnPropertyChanged(nameof(HasNoList));
        OnPropertyChanged(nameof(Title));
        RaiseProgressChanged();
    }

    /// <summary>
    /// Raises the property changes every progress indicator on the page depends on.
    /// </summary>
    private void RaiseProgressChanged()
    {
        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(ProgressText));
    }
}
