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
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Serialization;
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

            context.Page.Categories[0].Items[1].IsPicked = true;
            context.Page.Categories[1].Items[0].IsPicked = true;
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
            clothes.Items[0].IsPicked = true;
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

            context.Page.Categories[0].Items[0].IsPicked = true;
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
            context.Page.Categories[0].Items[0].IsPicked = true;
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

                context.Page.Categories[0].Items[0].IsPicked = false;
                Assert.Null(box.IsChecked);
                Assert.Same(context.Page.Catalog, window.GetVisualDescendants().OfType<ComboBox>().Single().SelectedItem);
            }
            finally
            {
                window.Close();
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
        public PageContext()
        {
            Session = new PickSession(Shell);
            Page = new PickItemsPageViewModel(
                Session,
                App.Catalogs,
                new CatalogOperations(App.Operations),
                App.BuildActions(new ScriptedFilePicker(), new RecordingInfoBarService()));
        }

        public TempApp App { get; } = new();

        public RecordingShellNavigation Shell { get; } = new();

        public PickSession Session { get; }

        public PickItemsPageViewModel Page { get; }

        public async System.Threading.Tasks.Task<WorkspaceEntry> AddCatalogAsync(string json)
        {
            WorkspaceEntry entry = await App.CatalogStore.ImportTextAsync(json);
            App.Catalogs.Track(entry);

            return entry;
        }

        public void Dispose() => App.Dispose();
    }
}
