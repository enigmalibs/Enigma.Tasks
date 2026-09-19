using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.App.UnitTests.Infrastructure;
using Enigma.Tasks.App.ViewModels.Pages;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.App.UnitTests;

/// <summary>
/// The everyday surface: a list, its categories, and a box per row.
/// </summary>
public sealed class ChecklistPageViewModelTests
{
    [Fact]
    public async Task TheJudithList_RendersEveryCategoryAndEveryRow()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        Assert.Equal(8, page.Categories.Count);
        Assert.Equal(94, page.Categories.Sum(category => category.Items.Count));
        Assert.Equal(
            ["Habits", "Dormir", "Change / bain", "Pharmacie", "Jouets", "Manger", "Promener", "Autre"],
            page.Categories.Select(category => category.Name));
        Assert.Equal("Liste Judith", page.Title);
        Assert.Equal("80 / 94", page.ProgressText);
        Assert.False(page.IsComplete);
        Assert.False(page.HasNoList);
        Assert.False(page.IsEmptyList);
    }

    [Fact]
    public async Task TickingARow_UpdatesTheCountsAndTheFile()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        CategoryCardViewModel dormir = page.Categories.Single(category => category.Name == "Dormir");
        ItemRowViewModel doudou = dormir.Items.Single(row => row.Text == "Doudou");

        Assert.False(doudou.IsDone);
        Assert.Equal("5 / 13", dormir.ProgressText);

        doudou.IsDone = true;

        Assert.True(doudou.IsDone);
        Assert.True(dormir.Category.Items[0].Done);
        Assert.Equal("6 / 13", dormir.ProgressText);
        Assert.Equal("81 / 94", page.ProgressText);

        await app.Lists.FlushAsync(TestContext.Current.CancellationToken);

        // Read the file back through the serializer rather than matching its text: what matters
        // is that the tick reached the disk, not how the line is indented.
        TaskList written = app.Json.Deserialize(
            await File.ReadAllTextAsync(app.Lists.Current!.Path, TestContext.Current.CancellationToken));

        Assert.True(written.Categories[1].Items.Single(item => item.Text == "Doudou").Done);
        Assert.Equal(81, ListProgress.Of(written).Done);
    }

    [Fact]
    public async Task TickingARow_RaisesOnlyWhatChanged()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        CategoryCardViewModel habits = page.Categories[0];
        CategoryCardViewModel dormir = page.Categories[1];

        int otherCardEvents = 0;
        dormir.PropertyChanged += (_, _) => otherCardEvents++;

        habits.Items[0].IsDone = !habits.Items[0].IsDone;

        Assert.Equal(0, otherCardEvents);
    }

    [Fact]
    public async Task UncheckAll_ClearsTheWholeListAndSavesIt()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        page.UncheckAllCommand.Execute(null);

        Assert.Equal("0 / 94", page.ProgressText);
        Assert.All(page.Categories, category => Assert.All(category.Items, row => Assert.False(row.IsDone)));
        Assert.All(page.Categories, category => Assert.False(category.IsComplete));

        await app.Lists.FlushAsync(TestContext.Current.CancellationToken);
        string written = await File.ReadAllTextAsync(app.Lists.Current!.Path, TestContext.Current.CancellationToken);
        Assert.DoesNotContain("\"done\": true", written, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CheckAll_TicksEverythingAndMarksTheListComplete()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        page.CheckAllCommand.Execute(null);

        Assert.Equal("94 / 94", page.ProgressText);
        Assert.True(page.IsComplete);
        Assert.All(page.Categories, category => Assert.True(category.IsComplete));
    }

    [Fact]
    public async Task SetAllDone_OnOneCategory_LeavesTheOthersAlone()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        CategoryCardViewModel dormir = page.Categories.Single(category => category.Name == "Dormir");

        Assert.Equal(8, page.SetAllDone(dormir, done: true));
        Assert.Equal(0, page.SetAllDone(dormir, done: true));

        Assert.True(dormir.IsComplete);
        Assert.Equal("13 / 13", dormir.ProgressText);
        Assert.Equal("88 / 94", page.ProgressText);
        // "Promener" still has unticked rows in the reference list — "Habits" does not, which is
        // exactly why it would be the wrong category to prove "the others are left alone" with.
        Assert.False(page.Categories.Single(category => category.Name == "Promener").IsComplete);
    }

    [Fact]
    public async Task FoldingACard_IsRememberedForThatList()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        string file = app.Lists.Current!.FileName;
        CategoryCardViewModel pharmacie = page.Categories.Single(category => category.Name == "Pharmacie");

        pharmacie.ToggleCollapsedCommand.Execute(null);

        Assert.True(pharmacie.IsCollapsed);
        Assert.False(pharmacie.IsExpanded);

        await WaitUntil(() => app.Settings.Current.CollapsedIn(file).Contains(pharmacie.Category.Id));

        // Rebuilding the page — what opening the list again does — restores the fold.
        page.Rebuild();
        Assert.True(page.Categories.Single(category => category.Name == "Pharmacie").IsCollapsed);
        Assert.False(page.Categories.Single(category => category.Name == "Habits").IsCollapsed);

        // And unfolding it takes it back out of the settings.
        page.Categories.Single(category => category.Name == "Pharmacie").ToggleCollapsedCommand.Execute(null);
        await WaitUntil(() => app.Settings.Current.CollapsedIn(file).Count == 0);
    }

    [Fact]
    public async Task OpeningADifferentList_RebuildsThePage()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        WorkspaceEntry other = await app.Store.CreateAsync("Vide", TestContext.Current.CancellationToken);
        app.Lists.Track(other);
        await app.Lists.OpenAsync(other, TestContext.Current.CancellationToken);

        Assert.Equal("Vide", page.Title);
        Assert.Empty(page.Categories);
        Assert.True(page.IsEmptyList);
        Assert.Equal("0 / 0", page.ProgressText);
    }

    [Fact]
    public void WithNoListOpen_ThePageSaysSoAndChangesNothing()
    {
        using TempApp app = new();
        ChecklistPageViewModel page = new(app.Lists, app.Settings);

        Assert.True(page.HasNoList);
        Assert.False(page.IsEmptyList);
        Assert.Equal("Aucune liste ouverte", page.Title);
        Assert.Equal("0 / 0", page.ProgressText);

        // Nothing to tick, and nothing that throws for trying.
        Assert.Equal(0, page.SetAllDone(null, done: true));
        page.Toggle(new TaskItem("i-1", "Fantôme"), true);
    }

    [Fact]
    public async Task AnEmptyCategory_SaysSoRatherThanShowingNothing()
    {
        using TempApp app = new();
        WorkspaceEntry entry = await app.Store.CreateAsync("Essai", TestContext.Current.CancellationToken);
        app.Operations.AddCategory(entry.List, "Vide");
        app.Lists.Track(entry);
        await app.Lists.OpenAsync(entry, TestContext.Current.CancellationToken);

        ChecklistPageViewModel page = new(app.Lists, app.Settings);

        CategoryCardViewModel card = Assert.Single(page.Categories);
        Assert.True(card.IsEmpty);
        Assert.Equal("0 / 0", card.ProgressText);
        Assert.False(card.IsComplete);
    }

    private static async Task<ChecklistPageViewModel> OpenJudithAsync(TempApp app)
    {
        WorkspaceEntry entry = await app.Store.ImportAsync(
            TestLists.JudithJsonPath,
            TestContext.Current.CancellationToken);

        app.Lists.Track(entry);
        await app.Lists.OpenAsync(entry, TestContext.Current.CancellationToken);

        return new ChecklistPageViewModel(app.Lists, app.Settings);
    }

    /// <summary>
    /// Waits for something the page does without awaiting — folding a card writes the settings in
    /// the background, because folding must not wait for a file.
    /// </summary>
    /// <param name="condition">What to wait for.</param>
    /// <returns>A task that completes once the condition holds.</returns>
    private static async Task WaitUntil(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);

        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "The settings were not written in time.");
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }
    }
}
