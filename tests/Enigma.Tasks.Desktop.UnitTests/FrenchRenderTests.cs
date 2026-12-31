using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The whole application in French, in the smallest window it allows, since French is longer than English;
/// and the change from one language to the other.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class FrenchRenderTests : IDisposable
{
    private const string Rome = """
        { "schemaVersion": 1, "name": "Rome", "categories": [ { "name": "Habits", "items": [ { "text": "Pull" }, { "text": "Gants" } ] } ] }
        """;

    private readonly HeadlessAvaloniaFixture _avalonia;
    private readonly string _installation = Path.Combine(Path.GetTempPath(), "enigma-tasks-app-tests", Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public FrenchRenderTests(HeadlessAvaloniaFixture avalonia)
    {
        _avalonia = avalonia;
        Directory.CreateDirectory(_installation);
    }

    /// <summary>
    /// Back to English, for the tests that come after.
    /// </summary>
    public void Dispose()
    {
        _avalonia.Run(() => App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.English));
        Directory.Delete(_installation, recursive: true);
    }

    [Fact]
    public void EveryText_IsInBothLanguages()
        => Assert.Empty(BilingualTexts.Check(
            typeof(Strings),
            nameof(Strings.AppName),
            nameof(Strings.Ok),
            nameof(Strings.English),
            nameof(Strings.French),
            nameof(Strings.RemoteConnectionExample),
            nameof(Strings.VersionFormat)));

    [Fact]
    public void EveryMessage_IsInBothLanguages()
    {
        Assert.True(PostgresConnectionString.TryParse("postgres://u@h/d?sslmode=disable&foo=bar", out PostgresConnectionImport? import, out _));

        Assert.Empty(BilingualTexts.Check(
            typeof(Messages),
            [
                new WorkspaceEntry("1", new TaskList("<list>")),
                import,
                new ListSharing(false, "<owner>", []),
            ],
            nameof(Messages.Progress),
            nameof(Messages.RemoteSaved)));
    }

    [Fact]
    public void WithNothingInIt_EveryPage_IsInFrench_AndFits()
        => Run((services, window) =>
        {
            Assert.Superset(new HashSet<string> { "Listes", "Catalogues", "Paramètres", "Aucune liste" }, Check(window));
            Assert.Equal("Enigma Tasks", window.Title);

            Go(services, ShellPage.Catalogs);
            Assert.Contains("Aucun catalogue", Check(window));
            Arrive(services, () => services.GetRequiredService<IPickSession>().StartNewList(ShellPage.Lists));
            Assert.Contains("Créez-en un dans «\u00A0Catalogues\u00A0», ou importez-y un fichier de liste.", Check(window));
        });

    [Fact]
    public void WithAListAndACatalog_EveryPage_IsInFrench_AndFits()
        => Run(
            (services, window) =>
            {
                ChecklistPageViewModel checklist = services.GetRequiredService<ChecklistPageViewModel>();

                Go(services, ShellPage.Lists);
                Assert.Superset(new HashSet<string> { "Mes listes", "1 catégorie · 2 éléments", "Actions de la liste" }, Check(window));
                services.GetRequiredService<ListsPageViewModel>().Cards[0].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal("Rome — Enigma Tasks", window.Title);
                Assert.Superset(new HashSet<string> { "Retour aux listes", "Tout décocher" }, Check(window));
                Assert.Equal(typeof(ListsPageView), services.GetRequiredService<IShellNavigation>().Service.SelectedItem?.PageType);
                Go(services, ShellPage.Settings);
                Go(services, ShellPage.Lists);
                Assert.Contains("Retour aux listes", Check(window));
                checklist.ToggleEditCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.Superset(new HashSet<string> { "Terminer les modifications", "Ajouter un élément…", "Supprimer l’élément" }, Check(window));

                Go(services, ShellPage.Catalogs);
                Assert.Superset(new HashSet<string> { "Mes catalogues", "Nouvelle liste…" }, Check(window));
                services.GetRequiredService<CatalogsPageViewModel>().Cards[0].OpenCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.Contains("Retour aux catalogues", Check(window));

                Arrive(services, () => services.GetRequiredService<IPickSession>().StartNewList(ShellPage.Lists));
                Assert.Superset(new HashSet<string> { "Nouvelle liste", "0 élément choisi", "Créer" }, Check(window));

                // The count takes its room from the title.
                services.GetRequiredService<PickItemsPageViewModel>().Categories[0].ToggleAllCommand.Execute(null);
                Dispatcher.UIThread.RunJobs();
                Assert.Superset(new HashSet<string> { "Nouvelle liste", "2 éléments choisis" }, Check(window));
            },
            Rome);

    [Fact]
    public void TheSettings_AreInFrench_AndFit()
        => Run((services, window) =>
        {
            Go(services, ShellPage.Settings);

            foreach (SettingsCardExpander card in window.GetVisualDescendants().OfType<SettingsCardExpander>())
            {
                card.IsExpanded = true;
            }

            Assert.Superset(new HashSet<string> { "Thème", "Sombre", "Langue", "Français", "Sur cet ordinateur", "À propos", "Format des fichiers" }, Check(window));

            services.GetRequiredService<SettingsPageViewModel>().Database.UseRemote = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Superset(new HashSet<string> { "Votre nom", "Tester la connexion", "Tout exporter…" }, Check(window));
        });

    /// <summary>
    /// The questions, which the control library shows in dialogs of its own.
    /// </summary>
    [Fact]
    public void TheDialogs_AreInFrench_AndFit()
        => Run(
            (services, window) =>
            {
                ListsPageViewModel lists = services.GetRequiredService<ListsPageViewModel>();
                CardViewModel catalog = services.GetRequiredService<CatalogsPageViewModel>().Cards[0];
                (Func<Task> Ask, string Text)[] questions =
                [
                    (() => lists.PasteListCommand.ExecuteAsync(null), "Coller une liste"),
                    (() => lists.Cards[0].RenameCommand.ExecuteAsync(null), "Renommer la liste"),
                    (() => lists.Cards[0].ShareCommand.ExecuteAsync(null), "Partager «\u00A0Rome\u00A0» avec — saisissez son nom"),
                    (() => lists.Cards[0].DeleteCommand.ExecuteAsync(null), "«\u00A0Rome\u00A0» contient 2 éléments. Toute la liste sera supprimée."),
                    (() => catalog.DeleteCommand.ExecuteAsync(null), "Supprimer ce catalogue\u00A0?"),
                ];

                foreach ((Func<Task> ask, string text) in questions)
                {
                    Task asked = ask();
                    UiPump.Until(() => ShownTexts.In(window).Contains(text));
                    Assert.Superset(new HashSet<string> { text, "Annuler" }, Check(window));
                    _ = window.HostDialog.HideAsync();
                    UiPump.Until(() => asked.IsCompleted);
                }
            },
            Rome);

    /// <summary>
    /// The rail, the window's title and the page, from the list of the settings page.
    /// </summary>
    [Fact]
    public void ChoosingALanguage_ChangesEverythingAtOnce_AndStaysOnTheSettings()
        => Run(
            (services, window) =>
            {
                IShellNavigation shell = services.GetRequiredService<IShellNavigation>();
                string? failure = null;
                shell.Service.NavigationFailed += (_, e) => failure = e.Phase + ": " + e.Exception;
                Go(services, ShellPage.Settings);
                Assert.Equal("Enigma Tasks", window.Title);
                Assert.Superset(new HashSet<string> { "Lists", "Catalogs", "Settings", "Language" }, ShownTexts.In(window).ToHashSet());

                Choose(AppLanguage.French);
                Assert.Equal("Enigma Tasks", window.Title);
                Assert.Superset(new HashSet<string> { "Listes", "Catalogues", "Paramètres", "Langue" }, Check(window));
                Assert.IsType<SettingsPageView>(shell.Service.CurrentPage);
                Assert.Equal(typeof(SettingsPageView), shell.Service.SelectedItem?.PageType);

                // The rail leads somewhere again.
                Go(services, ShellPage.Lists);
                Assert.Contains("Mes listes", Check(window));
                Go(services, ShellPage.Settings);

                Choose(AppLanguage.English);
                Assert.Equal("Enigma Tasks", window.Title);
                Assert.Superset(new HashSet<string> { "Lists", "Catalogs", "Settings", "Language" }, ShownTexts.In(window).ToHashSet());
                Assert.True(failure is null, failure);

                void Choose(AppLanguage language)
                {
                    ComboBox languages = Languages();
                    Control? page = shell.Service.CurrentPage;
                    languages.SelectedItem = languages.Items.Cast<LanguageOption>().Single(option => option.Value == language);
                    UiPump.Until(() => Localizer.Current == language && !ReferenceEquals(shell.Service.CurrentPage, page));
                    Dispatcher.UIThread.RunJobs();
                    window.UpdateLayout();
                    Assert.NotSame(languages, Languages());
                    Assert.Equal(language, Assert.IsType<LanguageOption>(Languages().SelectedItem).Value);
                }

                ComboBox Languages()
                    => window.GetVisualDescendants().OfType<ComboBox>().Single(box => box.ItemsSource is IEnumerable<LanguageOption>);
            },
            language: AppLanguage.English);

    /// <summary>
    /// What Avalonia's theme says by itself: a key it no longer has would leave its text in English.
    /// </summary>
    [Fact]
    public void TheThemesOwnTexts_FollowTheLanguage()
        => _avalonia.Run(() =>
        {
            Application application = Application.Current!;
            Dictionary<string, string> english = Read();

            App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.French);
            Assert.Equal(ThemeTexts.French, Read());
            Assert.Equal(["OK", "Type"], ThemeTexts.French.Where(text => english[text.Key] == text.Value).Select(text => text.Value));

            TextBox box = new() { Text = "Rome" };
            Window window = new() { Content = box };
            window.Show();
            MenuFlyout menu = Assert.IsType<MenuFlyout>(box.ContextFlyout);
            menu.ShowAt(box);
            window.UpdateLayout();
            Assert.Equal(["Couper", "Copier", "Coller"], menu.Items.OfType<MenuItem>().Select(item => item.Header));
            menu.Hide();
            window.Close();

            App.ApplyLanguage(new LanguageSwitcher(), AppLanguage.English);
            Assert.Equal(english, Read());

            Dictionary<string, string> Read() => ThemeTexts.French.Keys.ToDictionary(
                key => key,
                key => application.TryFindResource(key, out object? text) ? Assert.IsType<string>(text) : throw new KeyNotFoundException(key));
        });

    /// <summary>
    /// Shows the real window over an installation of its own, as small as it can be made.
    /// </summary>
    /// <param name="look">What to look at.</param>
    /// <param name="list">A list there is, and a catalog too.</param>
    /// <param name="language">What the settings say at the start.</param>
    private void Run(Action<IServiceProvider, MainWindow> look, string? list = null, AppLanguage language = AppLanguage.French)
        => _avalonia.Run(() =>
        {
            ServiceCollection services = [];
            services.AddLogging();
            App.ConfigureServices(services);
            services.AddSingleton(new DataLocation(
                Path.Combine(_installation, "settings.json"),
                Path.Combine(_installation, "tasks.db"),
                Path.Combine(_installation, "lists")));
            using ServiceProvider provider = services.BuildServiceProvider();
            ISettingsService settings = provider.GetRequiredService<ISettingsService>();
            Task saved = settings.UpdateAsync(current => current with { Language = language });
            UiPump.Until(() => saved.IsCompleted);
            App.ApplyLanguage(new LanguageSwitcher(), language);
            MainWindowViewModel viewModel = provider.GetRequiredService<MainWindowViewModel>();
            MainWindow window = provider.GetRequiredService<MainWindow>();
            window.DataContext = viewModel;
            App.ObserveLanguage(settings, new LanguageSwitcher(), viewModel);
            App.RegisterHosts(provider, window);
            (window.Width, window.Height) = (window.MinWidth, window.MinHeight);
            window.Show();

            Task ready = StartAsync();
            UiPump.Until(() => ready.IsCompleted);
            ready.GetAwaiter().GetResult();
            INavigationService navigation = provider.GetRequiredService<IShellNavigation>().Service;
            UiPump.Until(() => navigation.CurrentPage is not null);
            Dispatcher.UIThread.RunJobs();
            look(provider, window);

            window.Close();

            async Task StartAsync()
            {
                await viewModel.InitializeAsync();

                if (list is not null)
                {
                    foreach (IWorkspaceStore store in new[] { provider.GetRequiredService<IWorkspaceStore>(), provider.GetRequiredService<ICatalogStore>() })
                    {
                        await store.ImportAsync(new MemoryStream(Encoding.UTF8.GetBytes(list)));
                    }

                    await viewModel.RefreshCommand.ExecuteAsync(null);
                }
            }
        });

    private static void Go(IServiceProvider services, ShellPage page)
    {
        IShellNavigation shell = services.GetRequiredService<IShellNavigation>();
        shell.GoTo(page);
        UiPump.Until(() => shell.Service.CurrentPage?.GetType() == shell.Service.SelectedItem?.PageType);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// Does what leads to another page, and lets that page arrive: whoever starts a navigation does not await it.
    /// </summary>
    /// <param name="services">The application.</param>
    /// <param name="leave">What leads there.</param>
    private static void Arrive(IServiceProvider services, Action leave)
    {
        INavigationService navigation = services.GetRequiredService<IShellNavigation>().Service;
        Control? left = navigation.CurrentPage;
        leave();
        UiPump.Until(() => !ReferenceEquals(navigation.CurrentPage, left));
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>
    /// Fails on a text left in English or on one that does not fit, and gives the texts.
    /// </summary>
    private static HashSet<string> Check(Window window)
    {
        window.UpdateLayout();
        IReadOnlyList<string> shown = ShownTexts.In(window);
        Assert.Equal(string.Empty, string.Join(Environment.NewLine, ShownTexts.LeftInEnglish(shown, typeof(Strings))));
        Assert.Equal(string.Empty, string.Join(Environment.NewLine, ShownTexts.TooWide(window, window)));

        return [.. shown];
    }
}
