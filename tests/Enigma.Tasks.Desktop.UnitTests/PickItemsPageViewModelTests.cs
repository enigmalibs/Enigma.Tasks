using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Workspace;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The pick page: what is picked becomes a list, and the catalog stays as it was.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class PickItemsPageViewModelTests
{
    private const string Holidays =
        """
        {"name":"Holidays","categories":[
          {"name":"Papers","items":[{"text":"Passport"},{"text":"Tickets"}]},
          {"name":"Later","items":[]},
          {"name":"Clothes","items":[{"text":"Socks"},{"text":"Hat"},{"text":"Shirts"}]}]}
        """;

    private const string Work = """{"name":"Work","categories":[{"name":"Desk","items":[{"text":"Laptop"}]}]}""";

    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public PickItemsPageViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void ThePickedItems_BecomeTheOpenList_AndTheCatalogIsUnchanged()
    {
        Run(async context =>
        {
            WorkspaceEntry catalog = await context.AddCatalogAsync(Holidays);
            string before = ListJsonSerializer.Serialize(catalog.List);
            context.Session.StartNewList(ShellPage.Lists);

            Assert.Equal(ShellPage.PickItems, context.Shell.Current);
            Assert.Equal(["Papers", "Clothes"], context.Page.Categories.Select(card => card.Name));
            Assert.Equal("Holidays", context.Page.Name);
            Assert.False(context.Page.ConfirmCommand.CanExecute(null));

            context.Page.Categories[0].Items[1].IsTicked = true;
            context.Page.Categories[1].Items[0].IsTicked = true;
            Assert.Equal("2 items picked", context.Page.PickedText);
            context.Page.Name = "Rome";
            await context.Page.ConfirmCommand.ExecuteAsync(null);

            WorkspaceEntry list = Assert.Single(context.App.Lists.Entries);
            Assert.Same(list, context.App.Lists.Current);
            Assert.Equal(ShellPage.Checklist, context.Shell.Current);

            TaskList stored = (await context.App.StoredAsync(list.Id))!;
            Assert.Equal("Rome", stored.Name);
            Assert.Equal(["Papers", "Clothes"], stored.Categories.Select(category => category.Name));
            Assert.Equal(["Tickets", "Socks"], stored.Categories.SelectMany(category => category.Items).Select(item => item.Text));
            Assert.Equal(0, ListProgress.Of(stored).Done);
            Assert.Equal(before, ListJsonSerializer.Serialize((await context.App.StoredAsync(catalog.Id, ListKind.Catalog))!));
        });
    }

    [Fact]
    public void TheCategoryBox_PicksAllThenNone_AndShowsTheStateInBetween()
    {
        Run(async context =>
        {
            await context.AddCatalogAsync(Holidays);
            context.Session.StartNewList(ShellPage.Lists);
            PickCategoryViewModel clothes = context.Page.Categories[1];

            Assert.False(clothes.AllPicked);
            clothes.Items[0].IsTicked = true;
            Assert.Null(clothes.AllPicked);
            Assert.Equal("1 / 3", clothes.CountText);

            clothes.ToggleAllCommand.Execute(null);
            Assert.True(clothes.AllPicked);
            Assert.Equal(3, context.Page.PickedCount);

            clothes.ToggleAllCommand.Execute(null);
            Assert.False(clothes.AllPicked);
            Assert.False(context.Page.ConfirmCommand.CanExecute(null));
        });
    }

    [Fact]
    public void ChoosingAnotherCatalog_StartsAfresh_AndKeepsATypedName()
    {
        Run(async context =>
        {
            WorkspaceEntry holidays = await context.AddCatalogAsync(Holidays);
            WorkspaceEntry work = await context.AddCatalogAsync(Work);
            context.Session.StartNewList(ShellPage.Catalogs, work);
            Assert.Same(work, context.Page.Catalog);

            context.Page.Categories[0].Items[0].IsTicked = true;
            context.Page.Catalog = holidays;
            Assert.Equal("Holidays", context.Page.Name);
            Assert.Equal(0, context.Page.PickedCount);

            context.Page.Name = "Rome";
            context.Page.Catalog = work;
            Assert.Equal("Rome", context.Page.Name);
        });
    }

    [Fact]
    public void Cancel_GoesBackWhereItStarted_AndTheNextVisitStartsAfresh()
    {
        Run(async context =>
        {
            WorkspaceEntry catalog = await context.AddCatalogAsync(Holidays);
            context.Session.StartNewList(ShellPage.Catalogs, catalog);
            context.Page.Categories[0].Items[0].IsTicked = true;
            context.Page.Name = "Rome";

            context.Page.CancelCommand.Execute(null);
            Assert.Equal(ShellPage.Catalogs, context.Shell.Current);
            Assert.Empty(context.App.Lists.Entries);

            context.Session.StartNewList(ShellPage.Lists);
            Assert.Equal(0, context.Page.PickedCount);
            Assert.Equal("Holidays", context.Page.Name);
        });
    }

    [Fact]
    public void AddingToTheOpenList_SkipsWhatItHolds_AndFindsTheCategoryByName()
    {
        Run(async context =>
        {
            await context.AddCatalogAsync(Holidays);
            WorkspaceEntry list = await context.OpenListAsync(
                """{"name":"Rome","categories":[{"name":"clothes","items":[{"text":"SOCKS","done":true}]}]}""");
            ChecklistPageViewModel checklist = new(
                context.App.Lists,
                context.App.Settings,
                context.Editor,
                new ScriptedContentDialogService(),
                context.App.BuildActions(new ScriptedFilePicker(), context.InfoBar),
                context.Session);

            checklist.AddFromCatalogCommand!.Execute(null);

            Assert.Equal("Add to \"Rome\"", context.Page.Title);
            Assert.False(context.Page.MakesList);
            PickCategoryViewModel clothes = context.Page.Categories[1];
            PickItemViewModel socks = clothes.Items[0];
            Assert.True(socks.IsTicked);
            Assert.False(socks.CanPick);
            socks.IsTicked = false;
            Assert.True(socks.IsTicked);
            Assert.Equal("0 / 2", clothes.CountText);
            Assert.False(context.Page.ConfirmCommand.CanExecute(null));

            clothes.ToggleAllCommand.Execute(null);
            context.Page.Categories[0].Items[0].IsTicked = true;
            Assert.Equal(3, context.Page.PickedCount);
            await context.Page.ConfirmCommand.ExecuteAsync(null);

            Assert.Equal(ShellPage.Checklist, context.Shell.Current);
            Assert.Equal("3 items added to \"Rome\".", context.InfoBar.Last?.Message);
            Assert.Equal(["clothes", "Papers"], checklist.Categories.Select(card => card.Name));

            await context.App.Lists.FlushAsync();
            TaskList stored = (await context.App.StoredAsync(list.Id))!;
            Assert.Equal(["SOCKS", "Hat", "Shirts"], stored.Categories[0].Items.Select(item => item.Text));
            Assert.Equal(["Passport"], stored.Categories[1].Items.Select(item => item.Text));
            Assert.Equal(new ListProgress(1, 4), ListProgress.Of(stored));
            Assert.Single(context.App.Lists.Entries);
        });
    }

    [Fact]
    public void AddingGoesToTheListItStartedFrom_EvenWhenAnotherWasOpenedMeanwhile()
    {
        Run(async context =>
        {
            await context.AddCatalogAsync(Holidays);
            WorkspaceEntry rome = await context.OpenListAsync("""{"name":"Rome","categories":[]}""");
            context.Session.StartAddTo(rome);
            WorkspaceEntry other = await context.OpenListAsync("""{"name":"Other","categories":[]}""");

            context.Page.Categories[0].Items[0].IsTicked = true;
            await context.Page.ConfirmCommand.ExecuteAsync(null);

            Assert.Same(rome, context.App.Lists.Current);
            Assert.Single(rome.List.Categories);
            Assert.Empty(other.List.Categories);
        });
    }

    [Fact]
    public void WithoutACatalog_ThePageSaysSo()
    {
        Run(context =>
        {
            context.Session.StartNewList(ShellPage.Lists);

            Assert.True(context.Page.HasNoCatalog);
            Assert.Empty(context.Page.Categories);
            Assert.False(context.Page.ConfirmCommand.CanExecute(null));

            return System.Threading.Tasks.Task.CompletedTask;
        });
    }

    /// <summary>
    /// The three-state box is ticked by the control before its command runs; what is drawn must still
    /// be what is picked.
    /// </summary>
    [Fact]
    public void ClickingTheDrawnCategoryBox_ShowsWhatIsPicked()
    {
        Run(async context =>
        {
            await context.AddCatalogAsync(Holidays);
            context.Session.StartNewList(ShellPage.Lists);
            Window window = new()
            {
                Content = new PickItemsPageView { DataContext = context.Page },
                Width = 900,
                Height = 700,
            };
            window.Show();

            try
            {
                Dispatcher.UIThread.RunJobs();
                CheckBox box = window.GetVisualDescendants().OfType<CheckBox>().First(check => check.IsThreeState);

                foreach (bool expected in (bool[])[true, false, true])
                {
                    ClickOn(window, box);
                    Assert.Equal(expected, context.Page.Categories[0].AllPicked);
                    Assert.Equal(expected, box.IsChecked);
                }

                context.Page.Categories[0].Items[0].IsTicked = false;
                Assert.Null(box.IsChecked);
                Assert.Same(context.Page.Catalog, window.GetVisualDescendants().OfType<ComboBox>().Single().SelectedItem);
            }
            finally
            {
                window.Close();
            }
        });
    }

    /// <summary>
    /// Two people each have a catalog of the same name, and one of them shares it with the other.
    /// </summary>
    [Fact]
    public void TheSelector_SaysWhoSharedACatalog_AndNothingOfOnesOwn()
    {
        _avalonia.RunAsync(async () =>
        {
            using TempApp anna = new(name: "Anna");
            using PageContext bob = new(anna.OpenServerAs("Bob"));
            Assert.Null(await bob.App.Switcher.UseAsync(DatabaseKind.Remote));
            Assert.Null(await anna.Switcher.UseAsync(DatabaseKind.Remote));
            WorkspaceEntry hers = await anna.CatalogStore.ImportTextAsync(Holidays);
            await anna.CatalogStore.ShareAsync(hers, "Bob");
            WorkspaceEntry own = await bob.AddCatalogAsync(Holidays);
            await bob.App.Catalogs.RefreshAsync();
            WorkspaceEntry shared = bob.App.Catalogs.Entries.Single(entry => entry.Id == hers.Id);

            Assert.Equal([], CaptionsWhenPickingFrom(own));
            Assert.Equal(["Shared by Anna"], CaptionsWhenPickingFrom(shared));

            string?[] CaptionsWhenPickingFrom(WorkspaceEntry catalog)
            {
                bob.Session.StartNewList(ShellPage.Lists, catalog);
                Window window = new() { Content = new PickItemsPageView { DataContext = bob.Page }, Width = 900, Height = 700 };
                window.Show();

                try
                {
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    ComboBox selector = window.GetVisualDescendants().OfType<ComboBox>().Single();
                    Assert.Same(catalog, selector.SelectedItem);
                    TextBlock[] texts = [.. selector.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible)];
                    Assert.Contains(texts, text => text.Text == "Holidays" && text.Bounds.Width > 0);

                    return [.. texts.Where(text => text.Text?.StartsWith("Shared", StringComparison.Ordinal) == true).Select(text => text.Text)];
                }
                finally
                {
                    window.Close();
                }
            }
        });
    }

    private static void ClickOn(Window window, Control control)
    {
        Point centre = control.TranslatePoint(new(12, control.Bounds.Height / 2), window)!.Value;
        window.MouseDown(centre, MouseButton.Left);
        window.MouseUp(centre, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private void Run(Func<PageContext, System.Threading.Tasks.Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using PageContext context = new();
            await body(context);
        });

    /// <summary>
    /// The page over a temporary installation.
    /// </summary>
    private sealed class PageContext : IDisposable
    {
        public PageContext(TempApp? app = null)
        {
            App = app ?? new TempApp();
            Session = new PickSession(Shell);
            Editor = App.BuildEditor(InfoBar);
            Page = new PickItemsPageViewModel(
                Session,
                App.Catalogs,
                App.CatalogRules,
                App.BuildActions(new ScriptedFilePicker(), InfoBar),
                App.Lists,
                Editor);
        }

        public TempApp App { get; }

        public RecordingShellNavigation Shell { get; } = new();

        public RecordingInfoBarService InfoBar { get; } = new();

        public PickSession Session { get; }

        public IListEditor Editor { get; }

        public PickItemsPageViewModel Page { get; }

        public async System.Threading.Tasks.Task<WorkspaceEntry> AddCatalogAsync(string json)
        {
            WorkspaceEntry entry = await App.CatalogStore.ImportTextAsync(json);
            App.Catalogs.Track(entry);

            return entry;
        }

        public async System.Threading.Tasks.Task<WorkspaceEntry> OpenListAsync(string json)
        {
            WorkspaceEntry entry = await App.Store.ImportTextAsync(json);
            App.Lists.Track(entry);
            await App.Lists.OpenAsync(entry);

            return entry;
        }

        public void Dispose() => App.Dispose();
    }
}
