using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.App.Navigation;
using Enigma.Tasks.App.Services;
using Enigma.Tasks.App.UnitTests.Infrastructure;
using Enigma.Tasks.App.ViewModels.Pages;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.App.UnitTests;

/// <summary>
/// The library page: creating, opening, importing, exporting, copying, renaming and deleting a
/// list — with the file on disk checked at every step, because the file is the point.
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
            await context.Page.NewListCommand.ExecuteAsync(null);

            ListCardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Nouvelle liste", card.Name);
            Assert.Equal("nouvelle-liste.json", card.FileName);
            Assert.True(File.Exists(card.Entry.Path));
            Assert.True(card.IsOpen);
            Assert.Equal(ShellPage.Checklist, context.Shell.Current);
            Assert.False(context.Page.IsEmpty);
        });
    }

    /* ----------------------------------------------------------------- importing */

    [Fact]
    public void ImportFile_AddsTheListAndWritesItBackUnchanged()
    {
        Run(async context =>
        {
            string source = TestLists.JudithJsonPath;
            context.Picker.OpenPath = source;

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            ListCardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Liste Judith", card.Name);
            Assert.Equal("8 catégories · 94 éléments", card.Composition);
            Assert.Equal("80 / 94", card.ProgressText);

            // The file this application wrote is the file the web app wrote.
            Assert.Equal(TestLists.ReadJudithJson().TrimEnd('\n'), await File.ReadAllTextAsync(card.Entry.Path));

            // And the file that was imported has not been touched.
            Assert.Equal(TestLists.ReadJudithJson(), await File.ReadAllTextAsync(source));

            Assert.Equal(ShellPage.Checklist, context.Shell.Current);
            Assert.Equal(InfoBarSeverity.Success, Assert.Single(context.InfoBar.Shown).Severity);
        });
    }

    [Fact]
    public void ImportFile_ReadsAMarkdownListToo()
    {
        Run(async context =>
        {
            context.Picker.OpenPath = TestLists.JudithMarkdownPath;

            await context.Page.ImportFileCommand.ExecuteAsync(null);

            ListCardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Liste Judith", card.Name);
            Assert.Equal("liste-judith.json", card.FileName);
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

            ListCardViewModel card = Assert.Single(context.Page.Cards);
            Assert.Equal("Collée", card.Name);
            Assert.Equal("1 / 2", card.ProgressText);
            Assert.Equal(ShellPage.Checklist, context.Shell.Current);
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
            ListCardViewModel card = await ImportJudithAsync(context);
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
            ListCardViewModel card = await ImportJudithAsync(context);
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
            ListCardViewModel card = await ImportJudithAsync(context);
            context.Picker.SavePath = null;
            int before = context.InfoBar.Shown.Count;

            await card.ExportJsonCommand.ExecuteAsync(null);

            Assert.Equal(before, context.InfoBar.Shown.Count);
        });
    }

    /* ------------------------------------------------------ copying and renaming */

    [Fact]
    public void Duplicate_MakesASecondListWithItsOwnFile()
    {
        Run(async context =>
        {
            ListCardViewModel card = await ImportJudithAsync(context);

            await card.DuplicateCommand.ExecuteAsync(null);

            Assert.Equal(2, context.Page.Cards.Count);
            ListCardViewModel copy = context.Page.Cards.Single(other => other.Name.EndsWith("(copie)", StringComparison.Ordinal));
            Assert.Equal("liste-judith-copie.json", copy.FileName);
            Assert.True(File.Exists(copy.Entry.Path));
            Assert.True(File.Exists(card.Entry.Path));
            Assert.NotEqual(card.Entry.List.Categories[0].Id, copy.Entry.List.Categories[0].Id);
        });
    }

    [Fact]
    public void Rename_RenamesTheListAndItsFile()
    {
        Run(async context =>
        {
            ListCardViewModel card = await ImportJudithAsync(context);
            string oldPath = card.Entry.Path;

            context.Dialogs.Respond = dialog =>
            {
                TextBox box = Assert.IsType<TextBox>(DialogContent.Find<TextBox>(dialog));
                Assert.Equal("Liste Judith", box.Text);
                box.Text = "Vacances d'été";

                return DialogResult.Primary;
            };

            await card.RenameCommand.ExecuteAsync(null);

            Assert.Equal("Vacances d'été", card.Name);
            Assert.Equal("vacances-d-ete.json", card.FileName);
            Assert.False(File.Exists(oldPath));
            Assert.Contains(
                "\"name\": \"Vacances d'été\"",
                await File.ReadAllTextAsync(card.Entry.Path),
                StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Rename_Dismissed_ChangesNothing()
    {
        Run(async context =>
        {
            ListCardViewModel card = await ImportJudithAsync(context);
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
            ListCardViewModel card = await ImportJudithAsync(context);
            string path = card.Entry.Path;
            string? asked = null;

            context.Dialogs.Respond = dialog =>
            {
                asked = (DialogContent.Find<TextBlock>(dialog))?.Text;

                return DialogResult.None;
            };

            await card.DeleteCommand.ExecuteAsync(null);

            Assert.Equal("Supprimer cette liste ?", context.Dialogs.Last?.Title);
            Assert.Equal("« Liste Judith » contient 94 éléments. Toute la liste sera supprimée.", asked);
            Assert.True(File.Exists(path));
            Assert.Single(context.Page.Cards);
        });
    }

    [Fact]
    public void Delete_Confirmed_RemovesTheFileAndTheCard()
    {
        Run(async context =>
        {
            ListCardViewModel card = await ImportJudithAsync(context);
            string path = card.Entry.Path;
            context.Dialogs.Respond = _ => DialogResult.Primary;

            await card.DeleteCommand.ExecuteAsync(null);

            Assert.False(File.Exists(path));
            Assert.Empty(context.Page.Cards);
            Assert.True(context.Page.IsEmpty);
            Assert.Null(context.App.Lists.Current);
        });
    }

    /* ------------------------------------------------------------------- folder */

    [Fact]
    public void RevealFolder_ShowsTheWorkspace()
    {
        Run(context =>
        {
            context.Page.RevealFolderCommand.Execute(null);

            Assert.Equal([context.App.Root], context.System.Opened);

            return System.Threading.Tasks.Task.CompletedTask;
        });
    }

    [Fact]
    public void Refresh_ReReadsTheFolderAndReportsWhatItCouldNotRead()
    {
        Run(async context =>
        {
            await ImportJudithAsync(context);
            context.App.WriteRaw("cassee.json", "{ nope");

            await context.Page.RefreshCommand.ExecuteAsync(null);

            Assert.Single(context.Page.Cards);
            Assert.Equal(InfoBarSeverity.Warning, context.InfoBar.Last?.Severity);
        });
    }

    [Fact]
    public void Open_ShowsTheListAndMarksItsCard()
    {
        Run(async context =>
        {
            context.Picker.OpenPath = TestLists.JudithJsonPath;
            await context.Page.ImportFileCommand.ExecuteAsync(null);
            await context.Page.NewListCommand.ExecuteAsync(null);

            ListCardViewModel judith = context.Page.Cards.Single(card => card.Name == "Liste Judith");
            await judith.OpenCommand.ExecuteAsync(null);

            Assert.True(judith.IsOpen);
            Assert.False(context.Page.Cards.Single(card => card.Name == "Nouvelle liste").IsOpen);
            Assert.Same(judith.Entry, context.App.Lists.Current);
        });
    }

    private static async System.Threading.Tasks.Task<ListCardViewModel> ImportJudithAsync(PageContext context)
    {
        context.Picker.OpenPath = TestLists.JudithJsonPath;
        await context.Page.ImportFileCommand.ExecuteAsync(null);

        return context.Page.Cards.Single(card => card.Name == "Liste Judith");
    }

    private void Run(Func<PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext context = new();
            await body(context);
        });

    /// <summary>
    /// The library page over a temporary installation, with every dialog scripted.
    /// </summary>
    private sealed class PageContext : IDisposable
    {
        public PageContext()
        {
            App = new TempApp();
            Picker = new ScriptedFilePicker();
            InfoBar = new RecordingInfoBarService();
            System = new RecordingSystemInterop();
            Dialogs = new ScriptedContentDialogService();
            Shell = new RecordingShellNavigation();

            IListActions actions = App.BuildActions(Picker, InfoBar, System);
            Page = new ListsPageViewModel(App.Lists, actions, Dialogs, Shell);
        }

        public TempApp App { get; }

        public ScriptedFilePicker Picker { get; }

        public RecordingInfoBarService InfoBar { get; }

        public RecordingSystemInterop System { get; }

        public ScriptedContentDialogService Dialogs { get; }

        public RecordingShellNavigation Shell { get; }

        public ListsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
