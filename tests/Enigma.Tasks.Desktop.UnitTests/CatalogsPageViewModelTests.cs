using System;
using System.IO;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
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

            await context.Page.NewCatalogCommand.ExecuteAsync(null);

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
            CatalogCardViewModel card = await ImportJudithAsync(context);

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
            await context.Page.NewCatalogCommand.ExecuteAsync(null);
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

            await context.App.Catalogs.ReloadAsync();
            Assert.True(context.Page.IsBrowsing);
            await Assert.Single(context.Page.Cards).OpenCommand.ExecuteAsync(null);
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
            await context.App.Lists.OpenAsync(list);
            await context.Page.NewCatalogCommand.ExecuteAsync(null);

            Assert.True(context.Page.Editor.CanGoBack);
            await context.Page.Editor.BackCommand.ExecuteAsync(null);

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
            await context.Page.Editor.BackCommand.ExecuteAsync(null);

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
            CatalogCardViewModel card = await ImportJudithAsync(context);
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

    private static async System.Threading.Tasks.Task<CatalogCardViewModel> ImportJudithAsync(PageContext context)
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
    /// The page over a temporary installation, with every dialog scripted.
    /// </summary>
    private sealed class PageContext : IDisposable
    {
        public PageContext()
        {
            ICatalogActions actions = App.BuildCatalogActions(Picker, InfoBar);
            CatalogEditor editor = new(App.Catalogs, App.Operations, App.CatalogRules, InfoBar);
            Page = new CatalogsPageViewModel(
                App.Catalogs,
                actions,
                Dialogs,
                new CatalogEditorViewModel(App.Catalogs, App.Settings, editor, Dialogs, actions),
                new PickSession(Shell));
        }

        public TempApp App { get; } = new();

        public ScriptedFilePicker Picker { get; } = new();

        public RecordingInfoBarService InfoBar { get; } = new();

        public ScriptedContentDialogService Dialogs { get; } = new();

        public RecordingShellNavigation Shell { get; } = new();

        public CatalogsPageViewModel Page { get; }

        public void Dispose() => App.Dispose();
    }
}
