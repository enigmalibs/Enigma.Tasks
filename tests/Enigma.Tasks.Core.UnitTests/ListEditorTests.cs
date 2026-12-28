using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Every edit of the open list: what is saved, what is announced, and an undo that must not cross lists.
/// </summary>
public sealed class ListEditorTests : IDisposable
{
    private readonly TempCore _core = new();
    private readonly IListEditor _editor;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ListEditorTests() => _editor = _core.Get<IListEditor>();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private TaskList List => _core.Lists.Current!.List;

    private IEnumerable<string> Shown => List.Categories.Select(
        category => $"{category.Name}: {string.Join(' ', category.Items.Select(item => item.Text))}");

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    [Fact]
    public void WithNoOpenList_NothingChanges()
    {
        TaskCategory category = new("c1", "Habits");
        TaskItem item = new("i1", "Bodys");

        Assert.Null(_editor.AddCategory("Habits"));
        Assert.Null(_editor.AddItem(category, "Bodys"));
        Assert.Equal(0, _editor.SetAllDone(null, false));
        Assert.Equal(0, _editor.AddFromCatalog(new TaskList("Holidays"), new HashSet<string>()));
        Assert.False(_editor.Toggle(item, true));
        Assert.False(_editor.RenameCategory(category, "Hygiène"));
        Assert.False(_editor.RenameItem(item, "Chaussettes"));
        Assert.False(_editor.RemoveCategory(category));
        Assert.False(_editor.RemoveItem(item));
        Assert.False(_editor.MoveCategory(category, 1));
        Assert.False(_editor.MoveItem(item, 1));
        Assert.False(_editor.MoveCategoryToSlot(category, 0));
        Assert.False(_editor.MoveItemToSlot(item, category, 0));
        Assert.False(_editor.Undo());
        Assert.Empty(_core.Messages.Said);
    }

    [Fact]
    public async Task ATick_IsSaved_AndChangesNoStructure()
    {
        await OpenAsync("Habits: Bodys");
        TaskItem item = List.Categories[0].Items[0];
        Func<int> structural = Count(handler => _editor.StructureChanged += handler);

        Assert.True(_editor.Toggle(item, true));
        Assert.False(_editor.Toggle(item, true));

        Assert.Equal(0, structural());
        await _core.Lists.FlushAsync(Token);
        Assert.True((await StoredAsync()).Categories[0].Items[0].Done);
    }

    [Fact]
    public async Task SetAllDone_CountsWhatChanged_InTheListOrInACategory()
    {
        await OpenAsync("Habits: Bodys Pyjama", "Hygiène: Savon");
        _editor.Toggle(List.Categories[0].Items[0], true);

        Assert.Equal(1, _editor.SetAllDone(List.Categories[0], true));
        Assert.Equal(1, _editor.SetAllDone(null, true));
        Assert.Equal(0, _editor.SetAllDone(null, true));
        Assert.Equal(3, _editor.SetAllDone(null, false));
    }

    [Fact]
    public async Task BlankNamesAndTexts_AreRefused()
    {
        await OpenAsync("Habits: Bodys");
        TaskCategory category = List.Categories[0];

        Assert.Null(_editor.AddItem(category, "   "));
        Assert.False(_editor.RenameItem(category.Items[0], " "));
        Assert.False(_editor.RenameCategory(category, ""));
    }

    [Fact]
    public async Task EveryStructuralChange_IsAnnouncedOnce_AndSaved()
    {
        await OpenAsync("Habits: Bodys Pyjama", "Hygiène: Savon");
        Func<int> structural = Count(handler => _editor.StructureChanged += handler);
        TaskCategory habits = List.Categories[0];
        TaskCategory hygiene = List.Categories[1];

        Assert.True(_editor.RenameCategory(hygiene, "Bain"));
        Assert.True(_editor.RenameItem(habits.Items[1], "Bonnet"));
        Assert.True(_editor.MoveItem(habits.Items[0], 1));
        Assert.True(_editor.MoveCategory(hygiene, -1));
        Assert.Equal(["Bain: Savon", "Habits: Bonnet Bodys"], Shown);

        Assert.True(_editor.MoveItemToSlot(habits.Items[0], hygiene, 0));
        Assert.True(_editor.MoveCategoryToSlot(hygiene, 2));
        Assert.False(_editor.MoveCategoryToSlot(hygiene, 2));
        Assert.Equal(["Habits: Bodys", "Bain: Bonnet Savon"], Shown);

        Assert.Equal(6, structural());
        await _core.Lists.FlushAsync(Token);
        Assert.Equal(["Habits", "Bain"], (await StoredAsync()).Categories.Select(category => category.Name));
    }

    [Fact]
    public async Task ADeletion_IsAnnounced_AndCanBeUndoneOnce()
    {
        await OpenAsync("Habits: Bodys Pyjama", "Hygiène: Savon");

        Assert.True(_editor.RemoveItem(List.Categories[0].Items[0]));
        Assert.True(_editor.CanUndo);
        Assert.True(_editor.Undo());
        Assert.False(_editor.CanUndo);
        Assert.False(_editor.Undo());

        // As the button of a message does it, long after the fact.
        Assert.True(_editor.RemoveCategory(List.Categories[1]));
        Assert.Equal(["Habits: Bodys Pyjama"], Shown);
        _core.Messages.Undo!();

        Assert.Equal(["Habits: Bodys Pyjama", "Hygiène: Savon"], Shown);
        Assert.Equal(["deleted Bodys", "restored Bodys", "deleted Hygiène", "restored Hygiène"], _core.Messages.Said);
    }

    [Fact]
    public async Task OpeningAnotherList_ForgetsTheUndo()
    {
        await OpenAsync("Habits: Bodys");
        _editor.RemoveItem(List.Categories[0].Items[0]);

        _core.Lists.Open(null);

        Assert.False(_editor.CanUndo);
        _core.Messages.Undo!();
        Assert.Equal(["deleted Bodys"], _core.Messages.Said);
    }

    [Fact]
    public async Task ItemsPickedInACatalog_AreAddedOnce_AndAlwaysCounted()
    {
        await OpenAsync("Habits: Bodys");
        TaskList catalog = new("Holidays");
        catalog.Categories.Add(new TaskCategory("k1", "Habits", [new TaskItem("k2", "Bonnet"), new TaskItem("k3", "Gants")]));
        Func<int> additions = Count(handler => _editor.ItemsAdded += handler);

        Assert.Equal(2, _editor.AddFromCatalog(catalog, new HashSet<string> { "k2", "k3" }));
        Assert.Equal(0, _editor.AddFromCatalog(catalog, new HashSet<string> { "k2" }));

        Assert.Equal(["Habits: Bodys Bonnet Gants"], Shown);
        Assert.Equal(1, additions());
        Assert.Equal(["added 2 to Trip", "added 0 to Trip"], _core.Messages.Said);
    }

    [Fact]
    public async Task ACatalog_IsEditedOnItsOwn()
    {
        await OpenAsync("Habits: Bodys");
        ICatalogEditor catalogs = _core.Get<ICatalogEditor>();
        WorkspaceEntry holidays = await _core.Get<ICatalogStore>().CreateAsync("Holidays", Token);
        _core.Catalogs.Track(holidays);
        _core.Catalogs.Open(holidays);

        TaskCategory papers = catalogs.AddCategory("Papers")!;
        catalogs.RemoveCategory(papers);

        Assert.True(catalogs.CanUndo);
        Assert.False(_editor.CanUndo);
        Assert.Equal(["Habits: Bodys"], Shown);
    }

    /// <summary>
    /// Counts how many times an event is raised from now on.
    /// </summary>
    /// <param name="subscribe">Adds the handler to the event.</param>
    /// <returns>What reads the count.</returns>
    private static Func<int> Count(Action<EventHandler> subscribe)
    {
        int raised = 0;
        subscribe((_, _) => raised++);

        return () => raised;
    }

    /// <summary>
    /// Stores a list and opens it.
    /// </summary>
    /// <param name="categories">Its categories, each written "Name: item item".</param>
    private async Task OpenAsync(params string[] categories)
    {
        _core.Lists.Track(await _core.Store.CreateAsync("Trip", Token));
        _core.Lists.Open(_core.Lists.Entries[0]);

        foreach (string[] parts in categories.Select(category => category.Split(": ")))
        {
            TaskCategory category = _editor.AddCategory(parts[0])!;

            foreach (string text in parts[1].Split(' '))
            {
                _editor.AddItem(category, text);
            }
        }
    }

    private async Task<TaskList> StoredAsync()
        => Assert.Single(await _core.Elsewhere.GetAllAsync(ListKind.List, Token)).List;
}
