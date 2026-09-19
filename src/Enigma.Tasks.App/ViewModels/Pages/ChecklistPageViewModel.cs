using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.App.Resources;
using Enigma.Tasks.App.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.App.ViewModels.Pages;

/// <summary>
/// The open list: its name, how far through it is, and a card per category to tick off.
/// </summary>
/// <remarks>
/// Every change goes through <see cref="ListOperations"/> and then asks
/// <see cref="IActiveListService.Touch"/> for a save. Nothing here writes a file itself, and
/// nothing here decides what a move or a toggle means — that is the model's job, and the model
/// is shared with the web app this list may come from.
/// </remarks>
public sealed class ChecklistPageViewModel : PageViewModelBase
{
    private readonly IActiveListService _lists;
    private readonly ISettingsService _settings;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="lists">The lists the application knows about.</param>
    /// <param name="settings">Remembers which cards are folded.</param>
    public ChecklistPageViewModel(IActiveListService lists, ISettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(settings);

        _lists = lists;
        _settings = settings;

        CheckAllCommand = new RelayCommand(() => SetAllDone(category: null, done: true));
        UncheckAllCommand = new RelayCommand(() => SetAllDone(category: null, done: false));

        _lists.CurrentChanged += (_, _) => Rebuild();

        Rebuild();
    }

    /// <summary>
    /// Gets one card per category of the open list.
    /// </summary>
    public ObservableCollection<CategoryCardViewModel> Categories { get; } = [];

    /// <summary>
    /// Gets a value indicating whether a list is open.
    /// </summary>
    public bool HasList => _lists.Current is not null;

    /// <summary>
    /// Gets a value indicating whether the page shows its "nothing open" state.
    /// </summary>
    public bool HasNoList => !HasList;

    /// <summary>
    /// Gets a value indicating whether a list is open but holds no category yet.
    /// </summary>
    public bool IsEmptyList => HasList && Categories.Count == 0;

    /// <summary>
    /// Gets the open list's name, or the empty state's title.
    /// </summary>
    public string Title => _lists.Current?.List.Name ?? Strings.NoListTitle;

    /// <summary>
    /// Gets the "80 / 94" the header shows.
    /// </summary>
    public string ProgressText
    {
        get
        {
            ListProgress progress = Progress;

            return Messages.Progress(progress.Done, progress.Total);
        }
    }

    /// <summary>
    /// Gets the ticked share, as a percentage for the header's progress bar.
    /// </summary>
    public double ProgressPercent => Progress.Ratio * 100d;

    /// <summary>
    /// Gets a value indicating whether the whole list is ticked off.
    /// </summary>
    public bool IsComplete => Progress.IsComplete;

    /// <summary>Gets the command that ticks the whole list.</summary>
    public RelayCommand CheckAllCommand { get; }

    /// <summary>Gets the command that unticks the whole list — the one that makes a list reusable.</summary>
    public RelayCommand UncheckAllCommand { get; }

    /// <summary>
    /// Gets the list being edited, if any.
    /// </summary>
    public WorkspaceEntry? Entry => _lists.Current;

    private ListProgress Progress => _lists.Current is { } entry ? ListProgress.Of(entry.List) : default;

    /// <summary>
    /// Ticks or unticks one item and schedules a save.
    /// </summary>
    /// <param name="item">The item that was clicked.</param>
    /// <param name="done">Its new state.</param>
    public void Toggle(TaskItem item, bool done)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (_lists.Current is not { } entry)
        {
            return;
        }

        ListOperations.Toggle(entry.List, item.Id, done);

        RaiseProgressChanged();
        _lists.Touch();
    }

    /// <summary>
    /// Ticks or unticks everything, in one category or in the whole list.
    /// </summary>
    /// <param name="category">The card to change, or <see langword="null"/> for the whole list.</param>
    /// <param name="done">The state to set.</param>
    /// <returns>How many items actually changed.</returns>
    public int SetAllDone(CategoryCardViewModel? category, bool done)
    {
        if (_lists.Current is not { } entry)
        {
            return 0;
        }

        int changed = ListOperations.SetAllDone(entry.List, done, category?.Category.Id);

        if (changed == 0)
        {
            return 0;
        }

        foreach (CategoryCardViewModel card in category is null ? Categories : [category])
        {
            card.RefreshItems();
        }

        RaiseProgressChanged();
        _lists.Touch();

        return changed;
    }

    /// <summary>
    /// Writes the folded cards of the open list into the settings.
    /// </summary>
    /// <remarks>
    /// Fire-and-forget on purpose: folding a card must not wait for a file, and the settings
    /// service serialises its own writes. A failure to remember a fold is not worth interrupting
    /// anyone over.
    /// </remarks>
    public void OnCollapsedChanged()
    {
        if (_lists.Current is not { } entry)
        {
            return;
        }

        IReadOnlyList<string> folded =
            [.. Categories.Where(card => card.IsCollapsed).Select(card => card.Category.Id)];

        _ = _settings.UpdateAsync(settings => settings.WithCollapsed(entry.FileName, folded));
    }

    /// <summary>
    /// Rebuilds the cards from the open list — after a different list is opened, or after its
    /// structure changed.
    /// </summary>
    public void Rebuild()
    {
        Categories.Clear();

        if (_lists.Current is { } entry)
        {
            IReadOnlyList<string> folded = _settings.Current.CollapsedIn(entry.FileName);

            foreach (TaskCategory category in entry.List.Categories)
            {
                Categories.Add(new CategoryCardViewModel(category, this, folded.Contains(category.Id)));
            }
        }

        OnPropertyChanged(nameof(HasList));
        OnPropertyChanged(nameof(HasNoList));
        OnPropertyChanged(nameof(IsEmptyList));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Entry));
        RaiseProgressChanged();
    }

    private void RaiseProgressChanged()
    {
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
    }
}
