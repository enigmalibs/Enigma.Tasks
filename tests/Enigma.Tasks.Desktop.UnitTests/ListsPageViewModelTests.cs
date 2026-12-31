using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The lists page: creating, opening, importing, exporting, copying, renaming and deleting a
/// list — with what is stored checked at every step.
/// </summary>
/// <remarks>
/// Headless, because the dialogs these commands raise are built out of real controls.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class ListsPageViewModelTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public ListsPageViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    /* ------------------------------------------------------------------ creating */

    [Fact]
    public void NewList_CreatesOpensAndShowsIt()
    {
        Run(async context =>
        {
            await context.Page.NewCommand.ExecuteAsync(null);

            CardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("New list", card.Name);
            Assert.Equal("New list", (await context.App.StoredAsync(card.Entry.Id))?.Name);
            AssertShows(context, card);
            Assert.False(context.Page.IsEmpty);
        });
    }

    /* ---------------------------------------------------------------- refreshing */

    [Fact]
    public void Refresh_ShowsAListAddedElsewhere()
    {
        Run(async context =>
        {
            await context.Page.NewCommand.ExecuteAsync(null);
            await context.App.OpenElsewhere().InsertAsync("theirs", ListKind.List, new TaskList("Theirs"));
            CardViewModel mine = Assert.Single(context.Page.Cards);

            await context.Page.RefreshCommand.ExecuteAsync(null);

            Assert.Equal(["New list", "Theirs"], context.Page.Cards.Select(card => card.Name));
            Assert.Same(mine, context.Page.Cards[0]);
            Assert.Empty(context.InfoBar.Shown);
        });
    }

    [Fact]
    public void Refresh_WhenTheDatabaseCannotBeRead_SaysSoOnceAndLeavesTheCards()
    {
        Run(async context =>
        {
            await context.Page.NewCommand.ExecuteAsync(null);
            context.App.BreakDatabase();

            await context.Page.RefreshCommand.ExecuteAsync(null);

            Assert.Equal("New list", Assert.Single(context.Page.Cards).Name);
            Assert.Equal("Your lists could not be read", Assert.Single(context.InfoBar.Shown).Title);
        });
    }

    /// <summary>
    /// The server is still answering when another page is shown. A box ticked just before is saved all the same.
    /// </summary>
    [Fact]
    public void LeavingThePage_StopsARefresh_ThatChangesNothingAndSaysNothing()
    {
        Run(async context =>
        {
            await context.App.Server.InsertAsync("there", ListKind.List, new TaskList("There"));
            await context.App.Switcher.UseAsync(DatabaseKind.Remote);
            WorkspaceEntry entry = Assert.Single(context.App.Lists.Entries);
            await context.App.Server.InsertAsync("later", ListKind.List, new TaskList("Later"));
            context.App.RemoteRepository.ReadGate = new TaskCompletionSource().Task;
            entry.List.Name = "Changed";
            context.App.Scheduler.Schedule(entry);

            Task refresh = context.Page.RefreshCommand.ExecuteAsync(null);
            Assert.False(refresh.IsCompleted);
            Assert.True(await context.Page.OnDisappearingAsync());
            await refresh;

            Assert.Same(entry, Assert.Single(context.Page.Cards).Entry);
            Assert.Empty(context.InfoBar.Shown);
            Assert.Empty(context.App.Log.Entries);
            await context.App.Lists.FlushAsync();
            Assert.Equal(["Changed", "Later"], (await context.App.Server.GetAllAsync(ListKind.List)).Select(stored => stored.List.Name).Order());
        });
    }

    /* ----------------------------------------------------------------- importing */

    [Fact]
    public void ImportFile_StoresTheListUnchanged()
    {
        Run(async context =>
        {
            string source = TestLists.JudithJsonPath;
            context.Picker.OpenPath = source;

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            CardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Liste Judith", card.Name);
            Assert.Equal("8 categories · 94 items", card.Composition);
            Assert.Equal("80 / 94", card.ProgressText);

            Assert.Equal(TestLists.ReadJudithJson().TrimEnd('\n'), await StoredJsonAsync(context, card));

            // And the file that was imported has not been touched.
            Assert.Equal(TestLists.ReadJudithJson(), await File.ReadAllTextAsync(source));

            AssertShows(context, card);
            Assert.Equal(InfoBarSeverity.Success, Assert.Single(context.InfoBar.Shown).Severity);
        });
    }

    /// <summary>
    /// The info bar stays open until the user closes it, which may be never.
    /// </summary>
    [Fact]
    public void Commands_AreOver_WhileTheirReportIsStillOpen()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);

            context.Dialogs.Respond = dialog =>
            {
                DialogContent.Find<TextBox>(dialog)!.Text = "# Pasted\n\n- [ ] One";

                return DialogResult.Primary;
            };
            await context.Page.PasteListCommand.ExecuteAsync(null);

            await card.DuplicateCommand.ExecuteAsync(null);
            context.Picker.SavePath = Path.Combine(context.App.Root, "out.json");
            await card.ExportJsonCommand.ExecuteAsync(null);
            context.App.BreakDatabase();
            await context.Page.RefreshCommand.ExecuteAsync(null);

            Assert.False(context.InfoBar.Closed.IsCompleted);
            Assert.Equal(5, context.InfoBar.Shown.Count);
            Assert.All(
                [
                    context.Page.ImportFileCommand, context.Page.PasteListCommand, card.DuplicateCommand,
                    card.ExportJsonCommand, context.Page.RefreshCommand,
                ],
                command => Assert.True(command.CanExecute(null)),
                throwIfEmpty: true);
        });
    }

    [Fact]
    public void ImportFile_ReadsAMarkdownListToo()
    {
        Run(async context =>
        {
            context.Picker.OpenPath = TestLists.JudithMarkdownPath;

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            CardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Liste Judith", card.Name);
            Assert.Equal("0 / 87", card.ProgressText);
        });
    }

    [Fact]
    public void ImportFile_OfABrokenFile_ReportsItAndChangesNothing()
    {
        Run(async context =>
        {
            context.Picker.OpenPath = context.App.WriteRaw("cassee.json", "{ \"categories\": [");

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            Assert.Empty(context.Page.Cards);
            InfoBar bar = Assert.Single(context.InfoBar.Shown);
            Assert.Equal(InfoBarSeverity.Error, bar.Severity);
            Assert.Contains("cassee.json", bar.Message, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void ImportFile_Cancelled_SaysNothingAndDoesNothing()
    {
        Run(async context =>
        {
            context.Picker.OpenPath = null;

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            Assert.Empty(context.Page.Cards);
            Assert.Empty(context.InfoBar.Shown);
        });
    }

    [Fact]
    public void PasteList_ReadsWhatWasPasted()
    {
        Run(async context =>
        {
            context.Dialogs.Respond = dialog =>
            {
                TextBox box = Assert.IsType<TextBox>(DialogContent.Find<TextBox>(dialog));
                box.Text = "# Collée\n\n## Une\n\n- [x] A\n- [ ] B\n";

                return DialogResult.Primary;
            };

            await context.Page.PasteListCommand.ExecuteAsync(null);

            CardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Collée", card.Name);
            Assert.Equal("1 / 2", card.ProgressText);
            AssertShows(context, card);
        });
    }

    [Fact]
    public void PasteList_Dismissed_DoesNothing()
    {
        Run(async context =>
        {
            context.Dialogs.Respond = _ => DialogResult.None;

            await context.Page.PasteListCommand.ExecuteAsync(null);

            Assert.Empty(context.Page.Cards);
        });
    }

    /* ----------------------------------------------------------------- exporting */

    [Fact]
    public void ExportJson_WritesTheFileTheWebAppWouldHaveWritten()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            string destination = Path.Combine(context.App.Root, "..", "export", "copie.json");
            context.Picker.SavePath = destination;

            await card.ExportJsonCommand.ExecuteAsync(null);

            Assert.Equal("liste-judith.json", context.Picker.SuggestedFileName);
            Assert.Equal(ListFormat.Json, context.Picker.SuggestedFormat);
            Assert.Equal(TestLists.ReadJudithJson().TrimEnd('\n'), await File.ReadAllTextAsync(destination));
        });
    }

    [Fact]
    public void ExportMarkdown_WritesTheCanonicalMarkdown()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            string destination = Path.Combine(context.App.Root, "..", "export", "copie.md");
            context.Picker.SavePath = destination;

            await card.ExportMarkdownCommand.ExecuteAsync(null);

            Assert.Equal("liste-judith.md", context.Picker.SuggestedFileName);
            Assert.Equal(ListFormat.Markdown, context.Picker.SuggestedFormat);

            string markdown = await File.ReadAllTextAsync(destination);
            Assert.StartsWith("# Liste Judith\n\n## Habits\n\n- [x] Bodys\n", markdown, StringComparison.Ordinal);
            Assert.EndsWith("\n", markdown, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Export_Cancelled_WritesNothing()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            context.Picker.SavePath = null;
            int before = context.InfoBar.Shown.Count;

            await card.ExportJsonCommand.ExecuteAsync(null);

            Assert.Equal(before, context.InfoBar.Shown.Count);
        });
    }

    /* ------------------------------------------------------ copying and renaming */

    [Fact]
    public void Duplicate_MakesASecondList()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);

            await card.DuplicateCommand.ExecuteAsync(null);

            Assert.Equal(2, context.Page.Cards.Count);
            CardViewModel copy = context.Page.Cards.Single(other => other.Name.EndsWith("(copy)", StringComparison.Ordinal));
            Assert.NotNull(await context.App.StoredAsync(copy.Entry.Id));
            Assert.NotNull(await context.App.StoredAsync(card.Entry.Id));
            Assert.NotEqual(card.Entry.List.Categories[0].Id, copy.Entry.List.Categories[0].Id);
        });
    }

    [Fact]
    public void Rename_RenamesTheList()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            context.Dialogs.Respond = dialog =>
            {
                TextBox box = Assert.IsType<TextBox>(DialogContent.Find<TextBox>(dialog));
                Assert.Equal("Liste Judith", box.Text);
                box.Text = "Vacances d'été";

                return DialogResult.Primary;
            };

            await card.RenameCommand.ExecuteAsync(null);

            Assert.Equal("Vacances d'été", card.Name);
            Assert.Equal("Vacances d'été", (await context.App.StoredAsync(card.Entry.Id))?.Name);
        });
    }

    [Fact]
    public void Rename_Dismissed_ChangesNothing()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            context.Dialogs.Respond = _ => DialogResult.None;

            await card.RenameCommand.ExecuteAsync(null);

            Assert.Equal("Liste Judith", card.Name);
        });
    }

    /* ----------------------------------------------------------------- deleting */

    [Fact]
    public void Delete_AsksFirstAndSaysWhatWouldGo()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            string? asked = null;

            context.Dialogs.Respond = dialog =>
            {
                asked = (DialogContent.Find<TextBlock>(dialog))?.Text;

                return DialogResult.None;
            };

            await card.DeleteCommand.ExecuteAsync(null);

            Assert.Equal("Delete this list?", context.Dialogs.Last?.Title);
            Assert.Equal("\"Liste Judith\" holds 94 items. The whole list will be deleted.", asked);
            Assert.NotNull(await context.App.StoredAsync(card.Entry.Id));
            Assert.Single(context.Page.Cards);
        });
    }

    [Fact]
    public void Delete_Confirmed_RemovesTheListAndTheCard()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            context.Dialogs.Respond = _ => DialogResult.Primary;

            await card.DeleteCommand.ExecuteAsync(null);

            Assert.Null(await context.App.StoredAsync(card.Entry.Id));
            Assert.Empty(context.Page.Cards);
            Assert.True(context.Page.IsEmpty);
            Assert.Null(context.App.Lists.Current);
        });
    }

    /* ------------------------------------------------------------------- sharing */

    [Fact]
    public void Share_GivesTheListToTheOtherPerson_AndBothCardsSaySo()
    {
        RunShared(async (anna, bob) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(card));

            await ShareAsync(anna, card, " bob ");

            Assert.Equal("Share \"Groceries\" with — type their name", anna.Dialogs.Last?.Title);
            Assert.Equal((true, true, "Shared with Bob", true, "Delete…"), Sharing(card));
            AssertReported(anna, InfoBarSeverity.Success, "\"Groceries\" is now shared with Bob.");

            await bob.Page.RefreshCommand.ExecuteAsync(null);
            Assert.Equal((false, false, "Shared by Anna", true, "Leave"), Sharing(Assert.Single(bob.Page.Cards)));
        });
    }

    /// <summary>
    /// The info bar's task ends when the user closes the bar.
    /// </summary>
    [Fact]
    public void Share_DoesNotWaitForTheReportToBeClosed()
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            List<string?> changed = [];
            card.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

            await ShareAsync(anna, card, "Bob");

            Assert.Contains(nameof(CardViewModel.SharingText), changed);
            Assert.Contains(nameof(CardViewModel.CanStopSharing), changed);
            Assert.False(anna.InfoBar.Closed.IsCompleted);
        });
    }

    [Theory]
    [InlineData("Ana", InfoBarSeverity.Error, "Nobody called \"Ana\" uses this database yet. They appear once they have opened Enigma.Tasks with that name on the same remote database.")]
    [InlineData("anna", InfoBarSeverity.Error, "That is you: type the other person's name.")]
    public void Share_WithANameThatCannotBe_SaysWhy_AndSharesNothing(string name, InfoBarSeverity severity, string message)
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);

            await ShareAsync(anna, card, name);

            AssertReported(anna, severity, message);
            Assert.False(card.HasSharingText);
        });
    }

    [Fact]
    public void Share_ASecondTime_SaysThatItIsAlready()
    {
        RunShared(async (anna, _) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            await ShareAsync(anna, card, "Bob");

            await ShareAsync(anna, card, "BOB");

            Assert.Equal(2, anna.InfoBar.Shown.Count);
            Assert.Equal(
                (InfoBarSeverity.Info, "\"Groceries\" is already shared with BOB."),
                (anna.InfoBar.Last!.Severity, anna.InfoBar.Last.Message));
            Assert.Equal("Shared with Bob", card.SharingText);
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
    public void Share_OnThisComputer_SaysWhatSharingNeeds()
    {
        Run(async context =>
        {
            await context.App.Store.CreateAsync("Groceries");
            await context.App.Lists.ReloadAsync();

            await ShareAsync(context, Assert.Single(context.Page.Cards), "Bob");

            Assert.StartsWith("Nobody called \"Bob\" uses this database yet.", Assert.Single(context.InfoBar.Shown).Message, StringComparison.Ordinal);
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
    public void StopSharing_AsksFirst_ThenTakesTheListBack()
    {
        RunShared(async (anna, bob) =>
        {
            CardViewModel card = Assert.Single(anna.Page.Cards);
            await ShareAsync(anna, card, "Bob");

            anna.Dialogs.Respond = _ => DialogResult.None;
            await card.StopSharingCommand.ExecuteAsync(null);
            Assert.Equal("Shared with Bob", card.SharingText);
            Assert.Equal("Stop sharing \"Groceries\"?", anna.Dialogs.Last?.Title);
            Assert.Equal(
                "Bob will no longer see it. It stays with you.",
                DialogContent.Find<TextBlock>(anna.Dialogs.Last)?.Text);

            anna.Dialogs.Respond = _ => DialogResult.Primary;
            await card.StopSharingCommand.ExecuteAsync(null);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(card));
            Assert.Empty(await bob.App.Store.LoadAsync());
            Assert.Single(await anna.App.Store.LoadAsync());
        });
    }

    [Fact]
    public void Leave_AsksItsOwnQuestion_AndTheOwnerKeepsTheList()
    {
        RunShared(async (anna, bob) =>
        {
            await ShareAsync(anna, Assert.Single(anna.Page.Cards), "Bob");
            await bob.Page.RefreshCommand.ExecuteAsync(null);
            CardViewModel card = Assert.Single(bob.Page.Cards);
            bob.Dialogs.Respond = _ => DialogResult.Primary;

            await card.DeleteCommand.ExecuteAsync(null);

            Assert.Equal("Leave \"Groceries\"?", bob.Dialogs.Last?.Title);
            Assert.Equal(
                "You will no longer see it. It stays with Anna, who shared it.",
                DialogContent.Find<TextBlock>(bob.Dialogs.Last)?.Text);
            Assert.Equal("Leave", bob.Dialogs.Last?.PrimaryButtonText);
            AssertReported(bob, InfoBarSeverity.Success, "You left \"Groceries\".");
            Assert.Empty(bob.Page.Cards);

            // The owner's card follows at the next refresh.
            await anna.Page.RefreshCommand.ExecuteAsync(null);
            Assert.Equal((true, false, "", false, "Delete…"), Sharing(Assert.Single(anna.Page.Cards)));
        });
    }

    /* --------------------------------------------------------------- as a catalog */

    [Fact]
    public void SaveAsCatalog_CopiesTheList_AndLeavesItsTicks()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            string? before = await StoredJsonAsync(context, card);

            await Assert.IsType<ListCardViewModel>(card).SaveAsCatalogCommand.ExecuteAsync(null);

            WorkspaceEntry catalog = Assert.Single(context.App.Catalogs.Entries);
            TaskList stored = (await context.App.StoredAsync(catalog.Id, ListKind.Catalog))!;
            Assert.Equal("Liste Judith", stored.Name);
            Assert.Equal(new ListProgress(0, 94), ListProgress.Of(stored));
            Assert.Null(context.App.Catalogs.Current);
            Assert.Equal(before, await StoredJsonAsync(context, card));
            Assert.True(ListProgress.Of(card.Entry.List).Done > 0);
            Assert.Equal("\"Liste Judith\" was added to your catalogs.", context.InfoBar.Last?.Message);
        });
    }

    /* ------------------------------------------------------------------ opening */

    /// <summary>
    /// The list takes the place of the cards, as a catalog does on its own page.
    /// </summary>
    [Fact]
    public void Open_ShowsTheListInThePage_AndBackShowsTheCardsUpToDate()
    {
        Run(async context =>
        {
            CardViewModel judith = await ImportJudithAsync(context);
            await context.Page.NewCommand.ExecuteAsync(null);
            Assert.Equal("Back to the lists", context.Page.Editor.BackLabel);
            context.Page.Editor.BackCommand.Execute(null);
            Assert.Equal((true, false), (context.Page.IsBrowsing, context.Page.IsOpen));

            List<string?> changed = [];
            context.Page.PropertyChanged += (_, e) => changed.Add(e.PropertyName);
            judith.OpenCommand.Execute(null);

            AssertShows(context, judith);
            Assert.Superset(new HashSet<string?> { "IsOpen", "IsBrowsing" }, changed.ToHashSet());
            Assert.Empty(context.Shell.Visited);

            changed.Clear();
            context.Page.Editor.UncheckAllCommand.Execute(null);
            context.Page.Editor.BackCommand.Execute(null);

            Assert.True(context.Page.IsBrowsing);
            Assert.Superset(new HashSet<string?> { "IsOpen", "IsBrowsing" }, changed.ToHashSet());
            Assert.Equal("0 / 94", judith.ProgressText);
            Assert.Equal(2, context.Page.Cards.Count);
        });
    }

    /// <summary>
    /// F5, the arrows, and the attempts while the server is down all read the lists again.
    /// </summary>
    [Fact]
    public void Refresh_KeepsWhatThePageShows()
    {
        Run(async context =>
        {
            CardViewModel card = await ImportJudithAsync(context);
            await context.Page.RefreshCommand.ExecuteAsync(null);
            AssertShows(context, card);

            context.Page.Editor.BackCommand.Execute(null);
            await context.Page.RefreshCommand.ExecuteAsync(null);
            Assert.True(context.Page.IsBrowsing);
        });
    }

    [Fact]
    public void Refresh_WhenTheOpenListIsGone_ShowsTheCards()
    {
        Run(async context =>
        {
            await context.Page.NewCommand.ExecuteAsync(null);
            CardViewModel judith = await ImportJudithAsync(context);
            AssertShows(context, judith);
            await context.App.OpenElsewhere().DeleteAsync(judith.Entry.Id);

            await context.Page.RefreshCommand.ExecuteAsync(null);

            Assert.True(context.Page.IsBrowsing);
            Assert.Equal("New list", Assert.Single(context.Page.Cards).Name);
        });
    }

    /// <summary>
    /// The page shows the list of a card, and not the cards.
    /// </summary>
    private static void AssertShows(PageContext context, CardViewModel card)
    {
        Assert.Same(card.Entry, context.App.Lists.Current);
        Assert.Equal((true, false), (context.Page.IsOpen, context.Page.IsBrowsing));
        Assert.Equal(card.Name, context.Page.Editor.Title);
    }

    private static async System.Threading.Tasks.Task<string?> StoredJsonAsync(PageContext context, CardViewModel card)
        => await context.App.StoredAsync(card.Entry.Id) is { } list ? ListJsonSerializer.Serialize(list) : null;

    private static async System.Threading.Tasks.Task<CardViewModel> ImportJudithAsync(PageContext context)
    {
        context.Picker.OpenPath = TestLists.JudithJsonPath;
        await context.Page.ImportFileCommand.ExecuteAsync(null);

        return context.Page.Cards.Single(card => card.Name == "Liste Judith");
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

    /// <summary>
    /// Runs with two people on the same remote database. Both have opened the application on it, and Anna
    /// has one list.
    /// </summary>
    private void RunShared(Func<PageContext, PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext anna = new(new TempApp(name: "Anna"));
            using PageContext bob = new(anna.App.OpenServerAs("Bob"));
            Assert.Null(await bob.App.Switcher.UseAsync(DatabaseKind.Remote));
            Assert.Null(await anna.App.Switcher.UseAsync(DatabaseKind.Remote));
            await anna.App.Store.CreateAsync("Groceries");
            await anna.App.Lists.RefreshAsync();
            await body(anna, bob);
        });

    private void Run(Func<PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext context = new();
            await body(context);
        });

    /// <summary>
    /// The lists page over a temporary installation, with every dialog scripted.
    /// </summary>
    private sealed class PageContext : IDisposable
    {
        public PageContext(TempApp? app = null)
        {
            App = app ?? new TempApp();
            Picker = new ScriptedFilePicker();
            InfoBar = new RecordingInfoBarService();
            Dialogs = new ScriptedContentDialogService();
            Shell = new RecordingShellNavigation();

            ListTools tools = App.BuildTools(Picker, InfoBar);
            Page = new ListsPageViewModel(
                tools,
                App.BuildListCatalogActions(Picker, InfoBar, Shell),
                Dialogs,
                App.Create<ChecklistPageViewModel>(tools, Dialogs));
        }

        public TempApp App { get; }

        public ScriptedFilePicker Picker { get; }

        public RecordingInfoBarService InfoBar { get; }

        public ScriptedContentDialogService Dialogs { get; }

        public RecordingShellNavigation Shell { get; }

        public ListsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
