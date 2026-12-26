using System;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The Checklist page: ticking, folding, and every structural edit, on the reference list.
/// </summary>
public sealed class ChecklistPageViewModelTests
{
    [Fact]
    public async Task Open_BuildsOneCardPerCategoryWithItsRowsAndTheListsProgress()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        Assert.Equal("Liste Judith", page.Title);
        Assert.Equal(8, page.Categories.Count);
        Assert.Equal("Habits", page.Categories[0].Name);
        Assert.Equal(18, page.Categories[0].Items.Count);
        Assert.Equal("80 / 94", page.ProgressText);
        Assert.False(page.IsEditing);
        Assert.False(page.IsEmpty);
    }

    [Fact]
    public async Task TickingARow_TicksTheItemRecountsAndSaves()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        (CategoryCardViewModel card, ItemRowViewModel row) = FirstUndone(page);
        string before = card.DetailText;

        row.IsDone = true;
        await app.Get<IActiveListService>().FlushAsync(TestContext.Current.CancellationToken);

        Assert.True(row.Item.Done);
        Assert.Equal("81 / 94", page.ProgressText);
        Assert.NotEqual(before, card.DetailText);
        TaskList saved = (await app.StoredAsync(ListKind.List, app.Get<IActiveListService>().Current!.Id))!;
        Assert.True(saved.Categories.SelectMany(category => category.Items).Single(item => item.Id == row.Item.Id).Done);
    }

    [Fact]
    public async Task UntickAll_ResetsTheWholeListAndTheRows()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);

        page.UntickAllCommand.Execute(null);

        Assert.Equal("0 / 94", page.ProgressText);
        Assert.All(page.Categories.SelectMany(card => card.Items), row => Assert.False(row.IsDone), throwIfEmpty: true);
    }

    [Fact]
    public async Task UntickACategory_ResetsThatCategoryOnly()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        CategoryCardViewModel card = page.Categories.First(category => category.Items.Any(row => row.IsDone));
        int ticked = card.Items.Count(row => row.IsDone);

        card.UntickCommand.Execute(null);

        Assert.All(card.Items, row => Assert.False(row.IsDone), throwIfEmpty: true);
        Assert.Equal((80 - ticked).ToString(System.Globalization.CultureInfo.InvariantCulture) + " / 94", page.ProgressText);
    }

    [Fact]
    public async Task Folding_IsRememberedForThisList()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry entry = lists.Current!;
        CategoryCardViewModel card = page.Categories[2];

        card.ToggleCollapsedCommand.Execute(null);

        Assert.True(card.IsCollapsed);
        Assert.Equal([card.Category.Id], app.Get<ISettingsService>().Current.CollapsedIn(app.Get<IActiveListService>().Current!.Id));

        lists.Open(null);
        lists.Open(entry);

        Assert.True(page.Categories[2].IsCollapsed);
        Assert.False(page.Categories[0].IsCollapsed);
    }

    /// <summary>
    /// The card folds. That it will be open the next time is in the log, and stops nothing.
    /// </summary>
    [Fact]
    public async Task Folding_WhenItCannotBeRemembered_FoldsAllTheSame()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        app.BreakSettings();

        page.Categories[2].ToggleCollapsedCommand.Execute(null);

        Assert.True(page.Categories[2].IsCollapsed);
        Assert.IsType<SettingsNotSavedException>((await app.Log.WaitForAsync(1, TestContext.Current.CancellationToken)).Exception);
    }

    [Fact]
    public async Task AnEmptyList_OpensInEditMode()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = app.Get<ChecklistPageViewModel>();
        WorkspaceEntry entry = (await app.Get<IListActions>().CreateAsync("Vide", TestContext.Current.CancellationToken))!;

        app.Get<IActiveListService>().Open(entry);

        Assert.True(page.IsEmpty);
        Assert.True(page.IsEditing);
    }

    [Fact]
    public async Task AddCategory_AsksForANameAndAddsACardAtTheEnd()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task running = page.AddCategoryCommand.ExecuteAsync(null);
        dialog.InputText = "Plage";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal(9, page.Categories.Count);
        Assert.Equal("Plage", page.Categories[^1].Name);
    }

    /// <summary>
    /// Adding an item keeps the very same card — and with it the place the page is scrolled to — instead of
    /// rebuilding the page.
    /// </summary>
    [Fact]
    public async Task AddItem_AsksForItsNameAndKeepsTheCard()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        CategoryCardViewModel card = page.Categories[0];
        DialogService dialog = app.Get<DialogService>();

        Task adding = card.AddItemCommand.ExecuteAsync(null);
        Assert.Equal(("Add an item to Habits", string.Empty, "Add"), (dialog.Title, dialog.InputText, dialog.ConfirmText));
        dialog.InputText = "  Bonnet  ";
        dialog.ConfirmCommand.Execute(null);
        await adding;

        Assert.Same(card, page.Categories[0]);
        Assert.Equal("Bonnet", card.Items[^1].Text);
        Assert.Equal(19, card.Items.Count);
        Assert.Equal("80 / 95", page.ProgressText);
    }

    [Theory]
    [InlineData("Bonnet", false)]
    [InlineData("", true)]
    [InlineData("   ", true)]
    public async Task AddItem_CancelledOrWithoutAName_AddsNothing(string typed, bool confirm)
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task adding = page.Categories[0].AddItemCommand.ExecuteAsync(null);
        dialog.InputText = typed;

        if (confirm)
        {
            dialog.ConfirmCommand.Execute(null);
        }

        // Without a name the dialog does not confirm: it stays open, and Cancel is the way out.
        dialog.CancelCommand.Execute(null);
        await adding;

        Assert.False(dialog.IsOpen);
        Assert.Equal(18, page.Categories[0].Items.Count);
    }

    /// <summary>
    /// The list is read again when the application comes back to the foreground, dialog open or not.
    /// </summary>
    [Fact]
    public async Task AddItem_AfterTheListWasReadAgain_StillAddsIt()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task adding = page.Categories[0].AddItemCommand.ExecuteAsync(null);
        await app.Get<IActiveListService>().ReloadAsync(TestContext.Current.CancellationToken);
        dialog.InputText = "Bonnet";
        dialog.ConfirmCommand.Execute(null);
        await adding;

        Assert.Equal("Bonnet", page.Categories[0].Items[^1].Text);
    }

    [Fact]
    public async Task RenameItemAndCategory_StartFromTheCurrentText()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();
        CategoryCardViewModel card = page.Categories[0];
        ItemRowViewModel row = card.Items[0];

        Task renamingItem = row.RenameCommand.ExecuteAsync(null);
        Assert.Equal("Bodys", dialog.InputText);
        dialog.InputText = "Bodies";
        dialog.ConfirmCommand.Execute(null);
        await renamingItem;

        Task renamingCategory = card.RenameCommand.ExecuteAsync(null);
        Assert.Equal("Habits", dialog.InputText);
        dialog.InputText = "Vêtements";
        dialog.ConfirmCommand.Execute(null);
        await renamingCategory;

        Assert.Same(row, page.Categories[0].Items[0]);
        Assert.Equal("Bodies", row.Text);
        Assert.Equal("Vêtements", page.Categories[0].Name);
    }

    [Fact]
    public async Task DeleteLabel_NamesTheItem_AndFollowsARename()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();
        ItemRowViewModel row = page.Categories[0].Items[0];
        bool raised = false;
        row.PropertyChanged += (_, e) => raised |= e.PropertyName == nameof(ItemRowViewModel.DeleteLabel);

        Assert.Equal("Delete Bodys", row.DeleteLabel);

        Task renaming = row.RenameCommand.ExecuteAsync(null);
        dialog.InputText = "Bodies";
        dialog.ConfirmCommand.Execute(null);
        await renaming;

        Assert.Equal("Delete Bodies", row.DeleteLabel);
        Assert.True(raised);
    }

    [Fact]
    public async Task DeletingAnItem_OffersUndo_AndUndoPutsItBackWhereItWas()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        NotificationService notifications = app.Get<NotificationService>();
        CategoryCardViewModel card = page.Categories[0];
        TaskItem item = card.Items[3].Item;

        card.Items[3].DeleteCommand.Execute(null);

        Assert.DoesNotContain(card.Items, row => row.Item == item);
        Assert.Equal("Undo", notifications.ActionText);
        Assert.Equal("\"" + item.Text + "\" deleted.", notifications.Message);

        notifications.ActionCommand.Execute(null);

        Assert.Same(item, card.Items[3].Item);
        Assert.Equal("\"" + item.Text + "\" restored.", notifications.Message);
    }

    [Fact]
    public async Task DeletingACategoryThatHoldsItems_AsksFirst()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();
        CategoryCardViewModel card = page.Categories[1];

        Task declined = card.DeleteCommand.ExecuteAsync(null);
        Assert.True(dialog.IsDestructive);
        Assert.Equal("It still holds 13 items. You can undo this right after.", dialog.Message);
        dialog.CancelCommand.Execute(null);
        await declined;
        Assert.Equal(8, page.Categories.Count);

        Task confirmed = card.DeleteCommand.ExecuteAsync(null);
        dialog.ConfirmCommand.Execute(null);
        await confirmed;

        Assert.Equal(7, page.Categories.Count);
        Assert.DoesNotContain(page.Categories, category => category.Category == card.Category);
    }

    [Fact]
    public async Task DeletingAnEmptyCategory_DoesNotAsk()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        app.Get<IListEditor>().AddCategory("Vide");

        await page.Categories[^1].DeleteCommand.ExecuteAsync(null);

        Assert.False(app.Get<DialogService>().IsOpen);
        Assert.Equal(8, page.Categories.Count);
    }

    [Fact]
    public async Task MovingTheLastItemDown_HopsIntoTheNextCategory()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        TaskItem last = page.Categories[0].Items[^1].Item;

        page.Categories[0].Items[^1].MoveDownCommand.Execute(null);

        Assert.Equal(17, page.Categories[0].Items.Count);
        Assert.Same(last, page.Categories[1].Items[0].Item);
    }

    [Fact]
    public async Task MovingACategoryUp_SwapsItWithThePreviousOne()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        CategoryCardViewModel second = page.Categories[1];

        second.MoveUpCommand.Execute(null);

        Assert.Same(second, page.Categories[0]);
        Assert.Equal(["Dormir", "Habits"], page.Categories.Take(2).Select(card => card.Name));
    }

    [Fact]
    public async Task RenameList_StoresTheNewName()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        DialogService dialog = app.Get<DialogService>();

        Task running = page.RenameCommand.ExecuteAsync(null);
        Assert.Equal("Liste Judith", dialog.InputText);
        dialog.InputText = "Valise";
        dialog.ConfirmCommand.Execute(null);
        await running;

        Assert.Equal("Valise", page.Title);
        Assert.Equal(["Valise"], await app.StoredNamesAsync(ListKind.List));
    }

    [Fact]
    public async Task EditMode_EndsWhenAnotherListIsOpened()
    {
        using TempApp app = new(RecordingNavigation.Register);
        ChecklistPageViewModel page = await OpenJudithAsync(app);
        IActiveListService lists = app.Get<IActiveListService>();
        WorkspaceEntry judith = lists.Current!;
        Assert.False(page.IsEditing);
        page.IsEditing = true;

        // An empty list opens ready to be filled; one with items opens ready to be ticked.
        await app.Get<IListActions>().CreateAsync("Rome", TestContext.Current.CancellationToken);
        lists.Open(lists.Entries.Single(entry => entry.List.Name == "Rome"));
        Assert.True(page.IsEditing);

        lists.Open(judith);
        Assert.False(page.IsEditing);
    }

    private static async Task<ChecklistPageViewModel> OpenJudithAsync(TempApp app)
    {
        app.AddList(TestLists.ReadJudithJson());
        ChecklistPageViewModel page = app.Get<ChecklistPageViewModel>();
        IActiveListService lists = app.Get<IActiveListService>();
        await lists.ReloadAsync(TestContext.Current.CancellationToken);
        lists.Open(lists.Entries.Single());

        return page;
    }

    private static (CategoryCardViewModel Card, ItemRowViewModel Row) FirstUndone(ChecklistPageViewModel page)
    {
        CategoryCardViewModel card = page.Categories.First(category => category.Items.Any(row => !row.IsDone));

        return (card, card.Items.First(row => !row.IsDone));
    }
}
