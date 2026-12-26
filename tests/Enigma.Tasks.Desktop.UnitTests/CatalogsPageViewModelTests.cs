using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The catalogs page and its editor, with what is stored checked at every step.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CatalogsPageViewModelTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public CatalogsPageViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void NewCatalog_IsStoredAsACatalogAndOpened()
    {
        Run(async context =>
        {
            Assert.True(context.Page.IsEmpty);

            await context.Page.NewCommand.ExecuteAsync(null);

            WorkspaceEntry entry = Assert.Single(context.App.Catalogs.Entries);
            Assert.Equal("New catalog", (await context.App.StoredAsync(entry.Id, ListKind.Catalog))?.Name);
            Assert.Null(await context.App.StoredAsync(entry.Id));
            Assert.Empty(context.App.Lists.Entries);
            Assert.True(context.Page.IsOpen);
            Assert.False(context.Page.IsBrowsing);
            Assert.Equal("New catalog", context.Page.Editor.Title);
        });
    }

    [Fact]
    public void Import_OfATickedList_GivesACatalogWithNothingTicked()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);

            Assert.Equal("Liste Judith", card.Name);
            Assert.Equal("8 categories · 94 items", card.Composition);
            TaskList stored = (await context.App.StoredAsync(card.Entry.Id, ListKind.Catalog))!;
            Assert.Equal(new ListProgress(0, 94), ListProgress.Of(stored));
            Assert.Empty(context.App.Lists.Entries);
            Assert.Equal("\"Liste Judith\" was added to your catalogs.", context.InfoBar.Last?.Message);
        });
    }

    [Fact]
    public void AnOpenCatalog_IsAlwaysEditableAndCannotBeTicked()
    {
        Run(async context =>
        {
            await ImportJudithAsync(context);
            CatalogEditorViewModel editor = context.Page.Editor;
            ItemRowViewModel row = editor.Categories[0].Items[0];

            Assert.True(editor.IsEditing);
            Assert.False(editor.ToggleEditCommand.CanExecute(null));
            Assert.False(row.ShowsTick);
            Assert.True(row.ShowsText);
            Assert.False(editor.Categories[0].ShowsTickAll);

            row.IsDone = true;
            editor.CheckAllCommand.Execute(null);

            Assert.Equal(0, ListProgress.Of(context.App.Catalogs.Current!.List).Done);

            // The list's own edit mode is a preference this page must leave alone.
            Assert.False(context.App.Settings.Current.EditMode);
        });
    }

    [Fact]
    public void Edits_AreThereAfterARestart()
    {
        Run(async context =>
        {
            await context.Page.NewCommand.ExecuteAsync(null);
            CatalogEditorViewModel editor = context.Page.Editor;
            string id = context.App.Catalogs.Current!.Id;

            editor.AddCategoryCommand.Execute(null);
            CategoryCardViewModel card = Assert.Single(editor.Categories);
            card.RenameText = "Papers";
            card.CommitRenameCommand.Execute(null);
            foreach (string text in (string[])["Passport", "Tickets", "Map"])
            {
                card.NewItemText = text;
                card.AddItemCommand.Execute(null);
            }

            card.Items[2].DeleteCommand.Execute(null);
            Assert.True(editor.UndoCommand.CanExecute(null));
            editor.Categories[0].Items[0].MoveDownCommand.Execute(null);
            Assert.Equal("2 items", editor.Categories[0].CountText);
            editor.Categories[0].IsCollapsed = true;

            await context.App.Catalogs.FlushAsync();

            TaskList stored = (await context.App.StoredAsync(id, ListKind.Catalog))!;
            Assert.Equal("Papers", Assert.Single(stored.Categories).Name);
            Assert.Equal(["Tickets", "Passport"], stored.Categories[0].Items.Select(item => item.Text));

            editor.BackCommand.Execute(null);
            await context.App.Catalogs.ReloadAsync();
            Assert.True(context.Page.IsBrowsing);
            Assert.Single(context.Page.Cards).OpenCommand.Execute(null);
            Assert.True(Assert.Single(editor.Categories).IsCollapsed);
        });
    }

    [Fact]
    public void Back_ReturnsToTheCards_AndTheOpenListNeverChanged()
    {
        Run(async context =>
        {
            WorkspaceEntry list = await context.App.Store.CreateAsync("Rome");
            context.App.Lists.Track(list);
            context.App.Lists.Open(list);
            await context.Page.NewCommand.ExecuteAsync(null);

            Assert.True(context.Page.Editor.CanGoBack);
            context.Page.Editor.BackCommand.Execute(null);

            Assert.True(context.Page.IsBrowsing);
            Assert.Single(context.Page.Cards);
            Assert.Same(list, context.App.Lists.Current);
            Assert.Equal(list.Id, context.App.Settings.Current.LastListId);
        });
    }

    [Fact]
    public void RenameDuplicateAndDelete_AreStored()
    {
        Run(async context =>
        {
            await ImportJudithAsync(context);
            context.Page.Editor.BackCommand.Execute(null);

            context.Dialogs.Respond = dialog =>
            {
                ((TextBox)dialog.Content!).Text = "Holidays";

                return DialogResult.Primary;
            };
            await context.Page.Cards[0].RenameCommand.ExecuteAsync(null);
            Assert.Equal("Holidays", context.Page.Cards[0].Name);

            await context.Page.Cards[0].DuplicateCommand.ExecuteAsync(null);
            Assert.Equal(["Holidays", "Holidays (copy)"], context.Page.Cards.Select(card => card.Name));
            Assert.True(context.Page.IsBrowsing);

            context.Dialogs.Respond = _ => DialogResult.None;
            await context.Page.Cards[1].DeleteCommand.ExecuteAsync(null);
            Assert.Equal(2, context.Page.Cards.Count);

            context.Dialogs.Respond = _ => DialogResult.Primary;
            await context.Page.Cards[1].DeleteCommand.ExecuteAsync(null);

            Assert.Equal(
                ["Holidays"],
                (await context.App.Repository.GetAllAsync(ListKind.Catalog)).Select(stored => stored.List.Name));
        });
    }

    [Fact]
    public void Export_WritesAFileThatImportsAsAList()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            string path = Path.Combine(context.App.Root, "out.json");
            context.Picker.SavePath = path;

            await card.ExportJsonCommand.ExecuteAsync(null);

            WorkspaceEntry list = await context.App.Store.ImportAsync(path);
            Assert.Equal(new ListProgress(0, 94), ListProgress.Of(list.List));
        });
    }

    /// <summary>
    /// The page as it is drawn: no tick box anywhere once a catalog is open, and every row's label.
    /// </summary>
    [Fact]
    public void TheOpenCatalog_IsDrawnWithoutTickBoxes()
    {
        Run(async context =>
        {
            await ImportJudithAsync(context);
            Window window = new()
            {
                Content = new CatalogsPageView { DataContext = context.Page },
                Width = 900,
                Height = 700,
            };
            window.Show();

            try
            {
                Dispatcher.UIThread.RunJobs();
                window.UpdateLayout();

                Assert.DoesNotContain(window.GetVisualDescendants().OfType<CheckBox>(), box => box.IsEffectivelyVisible);
                Assert.Contains(
                    window.GetVisualDescendants().OfType<TextBlock>(),
                    text => text.IsEffectivelyVisible && text.Text == context.Page.Editor.Categories[0].Items[0].Text);
                Assert.DoesNotContain(window.GetVisualDescendants().OfType<ProgressBar>(), bar => bar.IsEffectivelyVisible);
            }
            finally
            {
                window.Close();
            }
        });
    }

    /* ------------------------------------------------------------------- sharing */

    [Fact]
    public void Share_GivesTheCatalogToTheOtherPerson_AndBothCardsSaySo()
    {
        RunShared(async (anna, bob) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(card));
            List<string?> changed = [];
            card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            await ShareAsync(anna, card, " bob ");

            Assert.Equal("Share \"Holidays\" with — type their name", anna.Dialogs.Last?.Title);
            Assert.Equal((true, true, "Shared with Bob", true, "Delete…"), Sharing(card));
            Assert.Contains(nameof(CardViewModel.HasSharingText), changed);
            Assert.Contains(nameof(CardViewModel.CanStopSharing), changed);
            AssertReported(anna, InfoBarSeverity.Success, "\"Holidays\" is now shared with Bob.");

            Assert.Empty(bob.Page.Cards);
            await bob.Page.RefreshCommand.ExecuteAsync(null);
            Assert.Equal((false, false, "Shared by Anna", true, "Leave"), Sharing(Assert.Single(bob.Page.Cards)));
            Assert.Empty(await bob.App.Store.LoadAsync());
        });
    }

    [Fact]
    public void Share_WithANameNobodyHas_SaysWhy_AndSharesNothing()
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);

            await ShareAsync(anna, card, "Ana");

            Assert.StartsWith("Nobody called \"Ana\" uses this database yet.", Assert.Single(anna.InfoBar.Shown).Message, StringComparison.Ordinal);
            Assert.False(card.HasSharingText);
        });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void Share_DismissedOrBlank_DoesNothing(string? typed)
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);

            await ShareAsync(anna, card, typed);

            Assert.Empty(anna.InfoBar.Shown);
            Assert.False(card.HasSharingText);
        });
    }

    [Fact]
    public void Share_WhenTheServerFails_SaysSo()
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            anna.App.RemoteRepository.Failure = "The server could not be reached.";

            await ShareAsync(anna, card, "Bob");

            AssertReported(anna, InfoBarSeverity.Error, "The server could not be reached.");
            Assert.False(card.HasSharingText);
        });
    }

    [Fact]
    public void StopSharing_AsksFirst_ThenTakesTheCatalogBack()
    {
        RunShared(async (anna, bob) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            await ShareAsync(anna, card, "Bob");

            anna.Dialogs.Respond = _ => DialogResult.None;
            await card.StopSharingCommand.ExecuteAsync(null);
            Assert.Equal("Shared with Bob", card.SharingText);
            Assert.Equal("Stop sharing \"Holidays\"?", anna.Dialogs.Last?.Title);
            Assert.Equal(
                "Bob will no longer see it. It stays with you.",
                DialogContent.Find<TextBlock>(anna.Dialogs.Last)?.Text);

            anna.Dialogs.Respond = _ => DialogResult.Primary;
            await card.StopSharingCommand.ExecuteAsync(null);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(card));
            Assert.Empty(await bob.App.CatalogStore.LoadAsync());
            Assert.Single(await anna.App.CatalogStore.LoadAsync());
        });
    }

    [Fact]
    public void Leave_AsksItsOwnQuestion_AndTheOwnerKeepsTheCatalog()
    {
        RunShared(async (anna, bob) =>
        {
            await ShareAsync(anna, Assert.Single(anna.Page.Cards), "Bob");
            await bob.Page.RefreshCommand.ExecuteAsync(null);
            bob.Dialogs.Respond = _ => DialogResult.Primary;

            await Assert.Single(bob.Page.Cards).DeleteCommand.ExecuteAsync(null);

            Assert.Equal("Leave \"Holidays\"?", bob.Dialogs.Last?.Title);
            Assert.Equal(
                "You will no longer see it. It stays with Anna, who shared it.",
                DialogContent.Find<TextBlock>(bob.Dialogs.Last)?.Text);
            Assert.Equal("Leave", bob.Dialogs.Last?.PrimaryButtonText);
            AssertReported(bob, InfoBarSeverity.Success, "You left \"Holidays\".");
            Assert.Empty(bob.Page.Cards);

            // The owner's card follows at the next refresh.
            await anna.Page.RefreshCommand.ExecuteAsync(null);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(Assert.Single(anna.Page.Cards)));
        });
    }

    /// <summary>
    /// Somebody has the catalog open while its owner takes it back.
    /// </summary>
    [Fact]
    public void ACatalogTakenBackWhileItIsOpen_ClosesAtTheNextRefresh()
    {
        RunShared(async (anna, bob) =>
        {
            await ShareAsync(anna, Assert.Single(anna.Page.Cards), "Bob");
            await bob.Page.RefreshCommand.ExecuteAsync(null);
            Assert.Single(bob.Page.Cards).OpenCommand.Execute(null);
            Assert.True(bob.Page.IsOpen);

            anna.Dialogs.Respond = _ => DialogResult.Primary;
            await Assert.Single(anna.Page.Cards).StopSharingCommand.ExecuteAsync(null);
            await bob.App.Catalogs.RefreshAsync();

            Assert.True(bob.Page.IsBrowsing);
            Assert.Empty(bob.Page.Cards);
        });
    }

    [Fact]
    public void ASharedCatalog_SaysSoOnItsCard_AndItsMenuFollowsWhoseItIs()
    {
        RunShared(async (anna, bob) =>
        {
            Assert.Equal((null, "Rename… | Duplicate | Share… | Export as JSON… | Export as Markdown… | Delete…"), Read(anna.Page));

            await ShareAsync(anna, Assert.Single(anna.Page.Cards), "Bob");
            await bob.Page.RefreshCommand.ExecuteAsync(null);

            Assert.Equal(("Shared with Bob", "Rename… | Duplicate | Share… | Stop sharing | Export as JSON… | Export as Markdown… | Delete…"), Read(anna.Page));
            Assert.Equal(("Shared by Anna", "Rename… | Duplicate | Export as JSON… | Export as Markdown… | Leave"), Read(bob.Page));
        });
    }

    /// <summary>
    /// Shows somebody's only catalog, and reads what its card says about sharing and what its menu offers.
    /// </summary>
    private static (string? Caption, string Menu) Read(CatalogsPageViewModel page)
    {
        Window window = new() { Width = 640, Height = 480, Content = new CatalogsPageView { DataContext = page } };
        window.Show();

        try
        {
            window.UpdateLayout();
            Button refresh = Button(Strings.Refresh);
            Assert.True(refresh.IsEffectivelyVisible);
            Assert.Same(page.RefreshCommand, refresh.Command);

            // The view is the lists page's: what only makes sense there is hidden here.
            Assert.False(Button(Strings.PasteList).IsVisible);
            Assert.False(Button(Strings.NewListFromCatalog).IsVisible);
            TextBlock? caption = window.GetVisualDescendants()
                .OfType<TextBlock>()
                .SingleOrDefault(text => text.IsEffectivelyVisible && text.Text?.StartsWith("Shared", StringComparison.Ordinal) == true);

            // Its entries are only bound to the card once the menu is open.
            Button more = Button(Strings.CatalogActions);
            MenuFlyout menu = Assert.IsType<MenuFlyout>(more.Flyout);
            menu.ShowAt(more);
            Dispatcher.UIThread.RunJobs();
            string offered = string.Join(" | ", menu.Items.OfType<MenuItem>().Where(item => item.IsVisible).Select(item => item.Header));
            menu.Hide();

            return (caption?.Text, offered);
        }
        finally
        {
            window.Close();
        }

        Button Button(string name) => window.GetVisualDescendants()
            .OfType<Button>()
            .Single(button => AutomationProperties.GetName(button) == name);
    }

    private static System.Threading.Tasks.Task ShareAsync(PageContext context, CardViewModel card, string? name)
    {
        context.Dialogs.Respond = dialog =>
        {
            DialogContent.Find<TextBox>(dialog)!.Text = name;

            return name is null ? DialogResult.None : DialogResult.Primary;
        };

        return card.ShareCommand.ExecuteAsync(null);
    }

    private static (bool IsOwner, bool CanStopSharing, string Text, bool HasText, string DeleteLabel) Sharing(CardViewModel card)
        => (card.IsOwner, card.CanStopSharing, card.SharingText, card.HasSharingText, card.DeleteLabel);

    private static void AssertReported(PageContext context, InfoBarSeverity severity, string message)
    {
        InfoBar shown = Assert.Single(context.InfoBar.Shown);
        Assert.Equal((severity, message), (shown.Severity, shown.Message));
    }

    private static async System.Threading.Tasks.Task<CardViewModel> ImportJudithAsync(PageContext context)
    {
        context.Picker.OpenPath = TestLists.JudithJsonPath;
        await context.Page.ImportFileCommand.ExecuteAsync(null);

        return context.Page.Cards.Single(card => card.Name == "Liste Judith");
    }

    /// <summary>
    /// Runs with two people on the same remote database. Both have opened the application on it, and Anna
    /// has one catalog.
    /// </summary>
    private void RunShared(Func<PageContext, PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext anna = new(new TempApp(name: "Anna"));
            using PageContext bob = new(anna.App.OpenServerAs("Bob"));
            Assert.Null(await bob.App.Switcher.UseAsync(DatabaseKind.Remote));
            Assert.Null(await anna.App.Switcher.UseAsync(DatabaseKind.Remote));
            await anna.App.CatalogStore.CreateAsync("Holidays");
            await anna.App.Catalogs.RefreshAsync();
            await body(anna, bob);
        });

    private void Run(Func<PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext context = new();
            await body(context);
        });

    /// <summary>
    /// The page over a temporary installation, with every dialog scripted.
    /// </summary>
    private sealed class PageContext : IDisposable
    {
        public PageContext(TempApp? app = null)
        {
            App = app ?? new TempApp();
            ICatalogActions actions = App.BuildCatalogActions(Picker, InfoBar);
            CatalogEditor editor = new(App.Catalogs, App.Operations, App.CatalogRules, new InfoBarEditorMessages(InfoBar));
            Page = new CatalogsPageViewModel(
                App.Catalogs,
                actions,
                Dialogs,
                App.Create<CatalogEditorViewModel>(editor, Dialogs, actions),
                new PickSession(Shell));
        }

        public TempApp App { get; }

        public ScriptedFilePicker Picker { get; } = new();

        public RecordingInfoBarService InfoBar { get; } = new();

        public ScriptedContentDialogService Dialogs { get; } = new();

        public RecordingShellNavigation Shell { get; } = new();

        public CatalogsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
