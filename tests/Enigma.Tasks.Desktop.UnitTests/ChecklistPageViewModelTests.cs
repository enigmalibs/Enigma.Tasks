using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The everyday surface: a list, its categories, a box per row — and, with edit mode on,
/// everything that changes its shape.
/// </summary>
/// <remarks>
/// Headless, because deleting and undoing raise real notifications and dialogs.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ChecklistPageViewModelTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public ChecklistPageViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    /* -------------------------------------------------------------- reading it */

    [Fact]
    public void TheJudithList_RendersEveryCategoryAndEveryRow()
    {
        Run(context =>
        {
            ChecklistPageViewModel page = context.Page;

            Assert.Equal(8, page.Categories.Count);
            Assert.Equal(94, page.Categories.Sum(category => category.Items.Count));
            Assert.Equal(
                ["Habits", "Dormir", "Change / bain", "Pharmacie", "Jouets", "Manger", "Promener", "Autre"],
                page.Categories.Select(category => category.Name));
            Assert.Equal("Liste Judith", page.Title);
            Assert.Equal("80 / 94", page.ProgressText);
            Assert.False(page.IsComplete);
            Assert.False(page.IsEmptyList);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void TickingARow_UpdatesTheCountsAndTheFile()
    {
        Run(async context =>
        {
            CategoryCardViewModel dormir = context.Card("Dormir");
            ItemRowViewModel doudou = dormir.Items.Single(row => row.Text == "Doudou");

            Assert.False(doudou.IsDone);
            Assert.Equal("5 / 13", dormir.ProgressText);

            doudou.IsDone = true;

            Assert.Equal("6 / 13", dormir.ProgressText);
            Assert.Equal("81 / 94", context.Page.ProgressText);

            TaskList written = await context.ReadStoredAsync();
            Assert.True(written.Categories[1].Items.Single(item => item.Text == "Doudou").Done);
        });
    }

    [Fact]
    public void TickingARow_RaisesNothingOnTheOtherCards()
    {
        Run(context =>
        {
            int otherCardEvents = 0;
            context.Card("Dormir").PropertyChanged += (_, _) => otherCardEvents++;

            context.Card("Habits").Items[0].IsDone = false;

            Assert.Equal(0, otherCardEvents);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void UncheckAll_ClearsTheWholeListAndSavesIt()
    {
        Run(async context =>
        {
            context.Page.UncheckAllCommand.Execute(null);

            Assert.Equal("0 / 94", context.Page.ProgressText);
            Assert.All(context.Page.Categories, card => Assert.All(card.Items, row => Assert.False(row.IsDone), throwIfEmpty: true), throwIfEmpty: true);

            TaskList written = await context.ReadStoredAsync();
            Assert.Equal(0, ListProgress.Of(written).Done);
        });
    }

    [Fact]
    public void CheckAll_TicksEverythingAndMarksTheListComplete()
    {
        Run(context =>
        {
            context.Page.CheckAllCommand.Execute(null);

            Assert.Equal("94 / 94", context.Page.ProgressText);
            Assert.True(context.Page.IsComplete);
            Assert.All(context.Page.Categories, card => Assert.True(card.IsComplete), throwIfEmpty: true);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void SetAllDone_OnOneCategory_LeavesTheOthersAlone()
    {
        Run(context =>
        {
            CategoryCardViewModel dormir = context.Card("Dormir");

            Assert.Equal(8, context.Page.SetAllDone(dormir, done: true));
            Assert.Equal(0, context.Page.SetAllDone(dormir, done: true));

            Assert.True(dormir.IsComplete);
            Assert.Equal("88 / 94", context.Page.ProgressText);

            // "Promener" still has unticked rows in the reference list — "Habits" does not, which
            // is exactly why it would be the wrong category to prove this with.
            Assert.False(context.Card("Promener").IsComplete);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void FoldingACard_IsRememberedForThatList()
    {
        Run(async context =>
        {
            string id = context.App.Lists.Current!.Id;
            CategoryCardViewModel pharmacie = context.Card("Pharmacie");

            Task written = context.App.NextSettingsChangeAsync();
            pharmacie.ToggleCollapsedCommand.Execute(null);

            Assert.True(pharmacie.IsCollapsed);
            Assert.False(pharmacie.IsExpanded);
            await written;
            Assert.Equal([pharmacie.Category.Id], context.App.Settings.Current.CollapsedIn(id));

            // The list is opened again, with cards of its own.
            WorkspaceEntry list = context.App.Lists.Current!;
            context.App.Lists.Open(null);
            context.App.Lists.Open(list);
            Assert.NotSame(pharmacie, context.Card("Pharmacie"));
            Assert.True(context.Card("Pharmacie").IsCollapsed);
            Assert.False(context.Card("Habits").IsCollapsed);

            // Closing and opening the list wrote settings of its own: the next change may still be one of those.
            context.Card("Pharmacie").ToggleCollapsedCommand.Execute(null);
            await Eventually.IsTrueAsync(() => context.App.Settings.Current.CollapsedIn(id).Count == 0, "the card was unfolded");
        });
    }

    [Fact]
    public void OpeningADifferentList_RebuildsThePage()
    {
        Run(async context =>
        {
            WorkspaceEntry other = await context.App.Store.CreateAsync("Vide");
            context.App.Lists.Track(other);
            context.App.Lists.Open(other);

            Assert.Equal("Vide", context.Page.Title);
            Assert.Empty(context.Page.Categories);
            Assert.True(context.Page.IsEmptyList);
            Assert.Equal("0 / 0", context.Page.ProgressText);
        });
    }

    [Fact]
    public void WithNoListOpen_ThereIsNothingToShowOrToChange()
    {
        Run(context =>
        {
            ChecklistPageViewModel empty = context.BuildPageWithoutList();

            Assert.False(empty.IsEmptyList);
            Assert.Empty(empty.Title);
            Assert.Equal("0 / 0", empty.ProgressText);
            Assert.Equal(0, empty.SetAllDone(null, done: true));
            empty.Toggle(new TaskItem("i-1", "Fantôme"), true);

            return Task.CompletedTask;
        });
    }

    /* ---------------------------------------------------------------- edit mode */

    [Fact]
    public void EditMode_IsOffByDefaultAndIsRemembered()
    {
        Run(async context =>
        {
            Assert.False(context.Page.IsEditing);
            Assert.Equal("Edit the list", context.Page.EditLabel);

            Task written = context.App.NextSettingsChangeAsync();
            context.Page.ToggleEditCommand.Execute(null);

            Assert.True(context.Page.IsEditing);
            Assert.Equal("Finish editing", context.Page.EditLabel);
            Assert.True(context.Card("Habits").IsEditing);
            Assert.True(context.Card("Habits").Items[0].IsEditing);

            await written;
            Assert.True(context.App.Settings.Current.EditMode);
        });
    }

    [Fact]
    public void AddItem_AppendsItToTheCardAndTheFile()
    {
        Run(async context =>
        {
            CategoryCardViewModel jouets = context.Card("Jouets");
            jouets.NewItemText = "  Cubes  ";

            jouets.AddItemCommand.Execute(null);

            Assert.Equal(5, jouets.Items.Count);
            Assert.Equal("Cubes", jouets.Items[^1].Text);
            Assert.Equal(string.Empty, jouets.NewItemText);
            Assert.Equal("95", context.Page.ProgressText.Split(" / ")[1]);

            TaskList written = await context.ReadStoredAsync();
            Assert.Equal("Cubes", written.Categories[4].Items[^1].Text);
        });
    }

    [Fact]
    public void AddItem_WithNothingTyped_DoesNothing()
    {
        Run(context =>
        {
            CategoryCardViewModel jouets = context.Card("Jouets");
            jouets.NewItemText = "   ";

            jouets.AddItemCommand.Execute(null);

            Assert.Equal(4, jouets.Items.Count);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void RenamingARow_InPlace_CommitsOnEnterAndKeepsTheTick()
    {
        Run(context =>
        {
            ItemRowViewModel row = context.Card("Jouets").Items[0];
            bool wasDone = row.IsDone;

            row.BeginRenameCommand.Execute(null);
            Assert.True(row.IsRenaming);
            Assert.Equal(row.Text, row.RenameText);

            row.RenameText = "Jouets en bois";
            row.CommitRenameCommand.Execute(null);

            Assert.False(row.IsRenaming);
            Assert.Equal("Jouets en bois", row.Text);
            Assert.Equal(wasDone, row.IsDone);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void RenamingARow_Cancelled_KeepsTheOldLabel()
    {
        Run(context =>
        {
            ItemRowViewModel row = context.Card("Jouets").Items[0];
            string before = row.Text;

            row.BeginRenameCommand.Execute(null);
            row.RenameText = "Autre chose";
            row.CancelRenameCommand.Execute(null);

            Assert.False(row.IsRenaming);
            Assert.Equal(before, row.Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void RenamingACategory_InPlace_Works()
    {
        Run(context =>
        {
            CategoryCardViewModel card = context.Card("Jouets");

            card.BeginRenameCommand.Execute(null);
            card.RenameText = "Jeux";
            card.CommitRenameCommand.Execute(null);

            Assert.Equal("Jeux", card.Name);
            Assert.Equal("Jeux", card.Category.Name);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void AddCategory_AppendsACardAndStartsRenamingIt()
    {
        Run(context =>
        {
            context.Page.AddCategoryCommand.Execute(null);

            CategoryCardViewModel card = context.Page.Categories[^1];
            Assert.Equal(9, context.Page.Categories.Count);
            Assert.Equal("New category", card.Name);
            Assert.True(card.IsRenaming);
            Assert.True(card.IsEmpty);

            return Task.CompletedTask;
        });
    }

    /* ------------------------------------------------------ deleting and undoing */

    [Fact]
    public void DeletingARow_TakesItOutAndOffersToUndo()
    {
        Run(async context =>
        {
            CategoryCardViewModel jouets = context.Card("Jouets");
            ItemRowViewModel row = jouets.Items[0];
            string text = row.Text;

            row.DeleteCommand.Execute(null);

            Assert.Equal(3, jouets.Items.Count);
            Assert.DoesNotContain(jouets.Items, item => item.Text == text);
            Assert.True(context.Page.UndoCommand.CanExecute(null));
            Assert.Contains("Ctrl+Z", context.InfoBar.Last!.Message, StringComparison.Ordinal);

            TaskList written = await context.ReadStoredAsync();
            Assert.Equal(3, written.Categories[4].Items.Count);

            context.Page.UndoCommand.Execute(null);

            CategoryCardViewModel after = context.Card("Jouets");
            Assert.Equal(4, after.Items.Count);
            Assert.Equal(text, after.Items[0].Text);
            Assert.False(context.Page.UndoCommand.CanExecute(null));
        });
    }

    /// <summary>
    /// The plan's own acceptance test: add three, rename one, delete one, undo — and the list is
    /// exactly what it was.
    /// </summary>
    [Fact]
    public void AddRenameDeleteThenUndo_LeavesTheListAsItWas()
    {
        Run(context =>
        {
            string before = ListJsonSerializer.Serialize(context.App.Lists.Current!.List);
            CategoryCardViewModel jouets = context.Card("Jouets");

            foreach (string text in (string[])["Un", "Deux", "Trois"])
            {
                jouets.NewItemText = text;
                jouets.AddItemCommand.Execute(null);
            }

            ItemRowViewModel second = jouets.Items.Single(row => row.Text == "Deux");
            second.BeginRenameCommand.Execute(null);
            second.RenameText = "Deux bis";
            second.CommitRenameCommand.Execute(null);

            ItemRowViewModel third = jouets.Items.Single(row => row.Text == "Trois");
            third.DeleteCommand.Execute(null);
            context.Page.UndoCommand.Execute(null);

            // Everything added is still there, in order, with the rename kept.
            Assert.Equal(
                ["Un", "Deux bis", "Trois"],
                context.Card("Jouets").Items.Skip(4).Select(row => row.Text));

            // And taking the three back out returns the list to the byte-for-byte original.
            CategoryCardViewModel after = context.Card("Jouets");

            foreach (ItemRowViewModel row in after.Items.Skip(4).ToList())
            {
                row.DeleteCommand.Execute(null);
            }

            Assert.Equal(before, ListJsonSerializer.Serialize(context.App.Lists.Current.List));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DeletingANonEmptyCategory_AsksFirst()
    {
        Run(async context =>
        {
            CategoryCardViewModel jouets = context.Card("Jouets");
            string? asked = null;
            context.Dialogs.Respond = dialog =>
            {
                asked = DialogContent.Find<TextBlock>(dialog)?.Text;

                return DialogResult.None;
            };

            await jouets.DeleteCommand.ExecuteAsync(null);

            Assert.Equal(8, context.Page.Categories.Count);
            Assert.Equal("Delete this category?", context.Dialogs.Last?.Title);
            Assert.Equal("\"Jouets\" holds 4 items. They will be deleted with the category.", asked);
        });
    }

    [Fact]
    public void DeletingACategory_Confirmed_TakesItOutAndCanBeUndone()
    {
        Run(async context =>
        {
            context.Dialogs.Respond = _ => DialogResult.Primary;

            await context.Card("Jouets").DeleteCommand.ExecuteAsync(null);

            Assert.Equal(7, context.Page.Categories.Count);
            Assert.Equal("76 / 90", context.Page.ProgressText);
            Assert.True(context.Page.UndoCommand.CanExecute(null));

            context.Page.UndoCommand.Execute(null);

            Assert.Equal(8, context.Page.Categories.Count);
            Assert.Equal("Jouets", context.Page.Categories[4].Name);
            Assert.Equal("80 / 94", context.Page.ProgressText);
        });
    }

    [Fact]
    public void DeletingAnEmptyCategory_DoesNotAsk()
    {
        Run(async context =>
        {
            context.Page.AddCategoryCommand.Execute(null);
            CategoryCardViewModel added = context.Page.Categories[^1];
            int dialogs = context.Dialogs.Shown.Count;

            await added.DeleteCommand.ExecuteAsync(null);

            Assert.Equal(8, context.Page.Categories.Count);
            Assert.Equal(dialogs, context.Dialogs.Shown.Count);
        });
    }

    [Fact]
    public void OpeningAnotherList_ForgetsTheUndo()
    {
        Run(async context =>
        {
            context.Card("Jouets").Items[0].DeleteCommand.Execute(null);
            Assert.True(context.Page.UndoCommand.CanExecute(null));

            WorkspaceEntry other = await context.App.Store.CreateAsync("Autre");
            context.App.Lists.Track(other);
            context.App.Lists.Open(other);

            Assert.False(context.Page.UndoCommand.CanExecute(null));
        });
    }

    /* ------------------------------------------------------- what stays in place */

    [Fact]
    public void AMoveADropAndAnUndo_KeepTheOtherCardsAndRows()
    {
        Run(context =>
        {
            CategoryCardViewModel[] cards = [.. context.Page.Categories];
            CategoryCardViewModel habits = cards[0];
            ItemRowViewModel[] rows = [.. habits.Items];

            rows[1].MoveUpCommand.Execute(null);
            Assert.Equal([rows[1], rows[0], .. rows[2..]], habits.Items);
            Assert.Equal((false, true), (rows[1].CanMoveUp, rows[0].CanMoveUp));

            cards[1].MoveUpCommand.Execute(null);
            Assert.Equal([cards[1], cards[0], .. cards[2..]], context.Page.Categories);

            // Into another category: a row of its own there, and all the others as they were.
            ItemRowViewModel[] others = [.. cards[1].Items];
            context.Page.Drag.Begin(rows[2]);
            context.Page.Drag.Over(others[0], below: false);
            Assert.True(context.Page.Drag.Drop());
            Assert.Equal([rows[1], rows[0], .. rows[3..]], habits.Items);
            Assert.Equal(others, cards[1].Items.Skip(1));
            Assert.Same(rows[2].Item, cards[1].Items[0].Item);
            Assert.False(others[0].DropAbove);

            rows[^1].DeleteCommand.Execute(null);
            context.Page.UndoCommand.Execute(null);
            Assert.Equal([rows[1], rows[0], .. rows[3..^1]], habits.Items.SkipLast(1));
            Assert.Same(rows[^1].Item, habits.Items[^1].Item);
            Assert.Equal([cards[1], cards[0], .. cards[2..]], context.Page.Categories);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void ARenameThatIsNotFinished_SurvivesARefreshAndAMove()
    {
        Run(async context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            ItemRowViewModel row = habits.Items[3];
            row.BeginRenameCommand.Execute(null);
            row.RenameText = "half a na";
            habits.NewItemText = "half an it";

            await context.App.Lists.RefreshAsync(TestContext.Current.CancellationToken);
            habits.Items[1].MoveUpCommand.Execute(null);

            Assert.Same(habits, context.Card("Habits"));
            Assert.Same(row, habits.Items[3]);
            Assert.Equal((true, "half a na", "half an it"), (row.IsRenaming, row.RenameText, habits.NewItemText));
        });
    }

    /* ---------------------------------------------------------------- reordering */

    [Fact]
    public void MoveButtons_ReorderRowsAndStopAtTheEnds()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            string second = habits.Items[1].Text;

            Assert.False(habits.Items[0].CanMoveUp);
            Assert.True(habits.Items[1].CanMoveUp);

            habits.Items[1].MoveUpCommand.Execute(null);

            CategoryCardViewModel after = context.Card("Habits");
            Assert.Equal(second, after.Items[0].Text);
            Assert.False(after.Items[0].CanMoveUp);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void MovingTheLastRowDown_HopsIntoTheNextCategory()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            string last = habits.Items[^1].Text;

            Assert.True(habits.Items[^1].CanMoveDown);
            habits.Items[^1].MoveDownCommand.Execute(null);

            Assert.Equal(17, context.Card("Habits").Items.Count);
            Assert.Equal(last, context.Card("Dormir").Items[0].Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void TheVeryLastRow_CannotMoveDown()
    {
        Run(context =>
        {
            CategoryCardViewModel autre = context.Card("Autre");

            Assert.False(autre.Items[^1].CanMoveDown);
            Assert.False(autre.Items[^1].MoveDownCommand.CanExecute(null));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void MoveButtons_ReorderCardsAndStopAtTheEnds()
    {
        Run(context =>
        {
            Assert.False(context.Page.Categories[0].CanMoveUp);
            Assert.False(context.Page.Categories[^1].CanMoveDown);

            context.Page.Categories[1].MoveUpCommand.Execute(null);

            Assert.Equal(["Dormir", "Habits"], context.Page.Categories.Take(2).Select(card => card.Name));

            return Task.CompletedTask;
        });
    }

    /* --------------------------------------------------------------- drag & drop */

    [Fact]
    public void DraggingARow_BelowAnother_InTheSameCategory()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            ItemRowViewModel first = habits.Items[0];
            string second = habits.Items[1].Text;
            string third = habits.Items[2].Text;

            context.Page.Drag.Begin(first);
            Assert.True(context.Page.Drag.IsActive);
            Assert.True(first.IsDragged);

            context.Page.Drag.Over(habits.Items[2], below: false);
            Assert.True(habits.Items[2].DropAbove);
            Assert.False(habits.Items[2].DropBelow);

            Assert.True(context.Page.Drag.Drop());
            Assert.False(context.Page.Drag.IsActive);

            // Dropped into the gap above the third row: second, first, third.
            Assert.Equal(
                [second, first.Text, third],
                context.Card("Habits").Items.Take(3).Select(row => row.Text));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DroppingARowBackIntoItsOwnGap_ChangesNothing()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            ItemRowViewModel first = habits.Items[0];

            context.Page.Drag.Begin(first);
            context.Page.Drag.Over(first, below: false);

            Assert.False(context.Page.Drag.Drop());
            Assert.Equal(first.Text, context.Card("Habits").Items[0].Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DraggingARow_OntoARowOfAnotherCategory()
    {
        Run(context =>
        {
            ItemRowViewModel bodys = context.Card("Habits").Items[0];
            string text = bodys.Text;
            CategoryCardViewModel dormir = context.Card("Dormir");

            context.Page.Drag.Begin(bodys);
            context.Page.Drag.Over(dormir.Items[0], below: true);

            Assert.True(context.Page.Drag.Drop());

            Assert.Equal(17, context.Card("Habits").Items.Count);
            Assert.Equal(text, context.Card("Dormir").Items[1].Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DraggingARow_OntoACardItself_PutsItAtTheEnd()
    {
        Run(context =>
        {
            ItemRowViewModel bodys = context.Card("Habits").Items[0];
            string text = bodys.Text;
            CategoryCardViewModel jouets = context.Card("Jouets");

            context.Page.Drag.Begin(bodys);
            context.Page.Drag.Over(jouets, below: false);
            Assert.True(jouets.DropInto);

            Assert.True(context.Page.Drag.Drop());

            Assert.Equal(5, context.Card("Jouets").Items.Count);
            Assert.Equal(text, context.Card("Jouets").Items[^1].Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DraggingARow_IntoAnEmptyCategory()
    {
        Run(context =>
        {
            context.Page.AddCategoryCommand.Execute(null);
            CategoryCardViewModel empty = context.Page.Categories[^1];
            empty.CancelRenameCommand.Execute(null);

            ItemRowViewModel bodys = context.Card("Habits").Items[0];
            string text = bodys.Text;

            context.Page.Drag.Begin(bodys);
            context.Page.Drag.Over(empty, below: false);

            Assert.True(context.Page.Drag.Drop());

            CategoryCardViewModel after = context.Page.Categories[^1];
            Assert.Equal(text, Assert.Single(after.Items).Text);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void DraggingACard_LandsItAboveOrBelowAnother()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Page.Categories[0];

            context.Page.Drag.Begin(habits);
            context.Page.Drag.Over(context.Page.Categories[2], below: true);
            Assert.True(context.Page.Categories[2].DropBelow);

            Assert.True(context.Page.Drag.Drop());

            Assert.Equal(
                ["Dormir", "Change / bain", "Habits", "Pharmacie"],
                context.Page.Categories.Take(4).Select(card => card.Name));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void ADraggedCard_IgnoresRowsUnderThePointer()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Page.Categories[0];
            context.Page.Drag.Begin(habits);

            // A card being dragged over a row is not a drop target: the view walks up to the
            // card, and the page refuses the row outright.
            context.Page.Drag.Over(context.Card("Dormir").Items[0], below: true);

            Assert.False(context.Card("Dormir").Items[0].DropBelow);
            Assert.False(context.Page.Drag.Drop());
            Assert.Equal("Habits", context.Page.Categories[0].Name);

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void CancellingADrag_LeavesEverythingWhereItWas()
    {
        Run(context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            ItemRowViewModel first = habits.Items[0];
            string before = ListJsonSerializer.Serialize(context.App.Lists.Current!.List);

            context.Page.Drag.Begin(first);
            context.Page.Drag.Over(habits.Items[3], below: true);
            context.Page.Drag.Cancel();

            Assert.False(context.Page.Drag.IsActive);
            Assert.False(first.IsDragged);
            Assert.False(habits.Items[3].DropBelow);
            Assert.False(context.Page.Drag.Drop());
            Assert.Equal(before, ListJsonSerializer.Serialize(context.App.Lists.Current.List));

            return Task.CompletedTask;
        });
    }

    [Fact]
    public void ADropIsWrittenToTheFile_Once()
    {
        Run(async context =>
        {
            CategoryCardViewModel habits = context.Card("Habits");
            ItemRowViewModel first = habits.Items[0];
            string text = first.Text;

            context.Page.Drag.Begin(first);
            context.Page.Drag.Over(habits.Items[4], below: true);
            context.Page.Drag.Drop();

            TaskList written = await context.ReadStoredAsync();
            Assert.Equal(text, written.Categories[0].Items[4].Text);
        });
    }

    [Fact]
    public void TheKeyboardPath_StillWorksWhileDragAndDropExists()
    {
        Run(context =>
        {
            // PHASE08's buttons are the accessible way to reorder, and they stay that way.
            CategoryCardViewModel habits = context.Card("Habits");
            string second = habits.Items[1].Text;

            habits.Items[1].MoveUpCommand.Execute(null);

            Assert.Equal(second, context.Card("Habits").Items[0].Text);

            return Task.CompletedTask;
        });
    }

    /* ------------------------------------------------------------------ plumbing */

    private void Run(Func<ChecklistContext, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using ChecklistContext context = new();
            await context.OpenJudithAsync();
            await body(context);
        });

    /// <summary>
    /// The checklist page over a temporary installation, with the reference list open.
    /// </summary>
    private sealed class ChecklistContext : IDisposable
    {
        public ChecklistContext()
        {
            App = new TempApp();
            InfoBar = new RecordingInfoBarService();
            Dialogs = new ScriptedContentDialogService();
            Actions = App.BuildActions(new ScriptedFilePicker(), InfoBar);
            Page = BuildPage();
        }

        public TempApp App { get; }

        public RecordingInfoBarService InfoBar { get; }

        public ScriptedContentDialogService Dialogs { get; }

        public IListActions Actions { get; }

        public ChecklistPageViewModel Page { get; private set; }

        public async Task OpenJudithAsync()
        {
            WorkspaceEntry entry = await App.Store.ImportAsync(TestLists.JudithJsonPath);
            App.Lists.Track(entry);
            App.Lists.Open(entry);

            Page = BuildPage();
        }

        public ChecklistPageViewModel BuildPageWithoutList()
        {
            using TempApp other = new();

            return other.Create<ChecklistPageViewModel>(other.BuildTools(new ScriptedFilePicker(), InfoBar), Dialogs);
        }

        public CategoryCardViewModel Card(string name)
            => Page.Categories.Single(card => card.Name == name);

        public async Task<TaskList> ReadStoredAsync()
        {
            await App.Lists.FlushAsync();

            return (await App.StoredAsync(App.Lists.Current!.Id))!;
        }

        public void Dispose() => App.Dispose();

        private ChecklistPageViewModel BuildPage()
            => App.Create<ChecklistPageViewModel>(new ListTools(App.Lists, Actions, App.BuildEditor(InfoBar)), Dialogs);
    }
}
