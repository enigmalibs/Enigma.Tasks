using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The whole application in French, on the narrowest phone: French is longer than English.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class FrenchRenderTests : IDisposable
{
    private const string Rome = """
        { "schemaVersion": 1, "name": "Rome", "categories": [ { "name": "Habits", "items": [ { "text": "Pull" }, { "text": "Gants" } ] } ] }
        """;

    private readonly HeadlessAvaloniaFixture _fixture;

    /// <summary>
    /// Initialises a new instance, in French.
    /// </summary>
    /// <param name="fixture">The headless platform.</param>
    public FrenchRenderTests(HeadlessAvaloniaFixture fixture)
    {
        _fixture = fixture;
        Localizer.Current = AppLanguage.French;
    }

    /// <summary>
    /// Back to English, for the tests that come after.
    /// </summary>
    public void Dispose() => Localizer.Current = AppLanguage.English;

    [Fact]
    public void EveryText_IsInBothLanguages()
        => Assert.Empty(BilingualTexts.Check(
            typeof(Strings),
            nameof(Strings.AppName),
            nameof(Strings.Ok),
            nameof(Strings.VersionLine),
            nameof(Strings.RemoteSummary),
            nameof(Strings.RemoteConnectionExample)));

    [Fact]
    public void WithNothingInIt_EveryPage_IsInFrench_AndFits()
    {
        using TempApp app = new();

        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);

            Assert.Contains("Aucune liste", Check(window));
            await app.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);
            Assert.Contains("Ouvrir les catalogues", Check(window));
            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            Assert.Contains("Aucun catalogue", Check(window));
            await app.Get<IListActions>().CreateAsync("Rome");
            await app.Get<INavigationService>().PushAsync(ShellPage.Lists);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Assert.Contains("Cette liste est vide", Check(window));

            window.Close();
        });
    }

    [Fact]
    public void WithAListAndACatalog_EveryPage_IsInFrench_AndFits()
    {
        using TempApp app = new();
        app.AddList(Rome);
        app.AddCatalog(Rome);

        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            ChecklistPageViewModel checklist = app.Get<ChecklistPageViewModel>();

            Assert.Superset(new HashSet<string> { "Listes", "Catalogues", "Paramètres", "Actions pour Rome", "Enregistrer comme catalogue" }, Check(window));

            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Assert.Contains("Tout décocher", Check(window));
            checklist.EditCommand.Execute(null);
            Assert.Superset(new HashSet<string> { "Ajouter un élément", "Ajouter un élément à Habits", "Ajouter une catégorie" }, Check(window));

            await app.Get<INavigationService>().PushAsync(ShellPage.Catalogs);
            Assert.Contains("2 éléments", Check(window));
            await app.Get<CatalogsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            Assert.Contains("Supprimer Pull", Check(window));

            await app.Get<INavigationService>().PushAsync(ShellPage.Lists);
            await app.Get<ListsPageViewModel>().NewListFromCatalogCommand.ExecuteAsync(null);
            Assert.Contains("Choisir un catalogue", Check(window));
            await app.Get<ChooseCatalogPageViewModel>().Cards[0].ChooseCommand.ExecuteAsync(null);
            Assert.Superset(new HashSet<string> { "Nouvelle liste", "depuis Rome", "Créer" }, Check(window));

            window.Close();
        });
    }

    [Fact]
    public void TheSettings_AreInFrench_AndFit()
    {
        using TempApp app = new();

        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            await app.Get<INavigationService>().PushAsync(ShellPage.Settings);
            Assert.Superset(new HashSet<string> { "Thème", "Sur ce téléphone", "Tout exporter" }, Check(window));

            app.Get<SettingsPageViewModel>().UseRemote = true;
            await app.Get<SettingsPageViewModel>().LastSwitch;
            Assert.Superset(new HashSet<string> { "Pas encore configurée.", "Configurer" }, Check(window));

            await app.Get<INavigationService>().PushAsync(ShellPage.RemoteDatabase);
            Assert.Superset(new HashSet<string> { "Votre nom", "Chaîne de connexion", "Tester la connexion" }, Check(window));

            window.Close();
        });
    }

    /// <summary>
    /// Every question the application asks, the longest wording of each kind among them.
    /// </summary>
    [Fact]
    public void TheDialogs_AreInFrench_AndFit()
    {
        using TempApp app = new();
        app.AddList(Rome);
        app.AddCatalog(Rome);

        _fixture.RunAsync(async () =>
        {
            Window window = await ShowAsync(app);
            await app.Get<ListsPageViewModel>().Cards[0].OpenCommand.ExecuteAsync(null);
            ListCardViewModel list = app.Get<ListsPageViewModel>().Cards[0];
            CatalogCardViewModel catalog = app.Get<CatalogsPageViewModel>().Cards[0];
            CategoryCardViewModel category = app.Get<ChecklistPageViewModel>().Categories[0];
            (Func<Task> Ask, string Title)[] questions =
            [
                (() => app.Get<ListsPageViewModel>().NewListCommand.ExecuteAsync(null), "Nouvelle liste"),
                (() => list.RenameCommand.ExecuteAsync(null), "Renommer la liste"),
                (() => list.ShareCommand.ExecuteAsync(null), "Partager «\u00A0Rome\u00A0» avec"),
                (() => list.DeleteCommand.ExecuteAsync(null), "Supprimer «\u00A0Rome\u00A0»\u00A0?"),
                (() => app.Get<CatalogsPageViewModel>().NewCatalogCommand.ExecuteAsync(null), "Nouveau catalogue"),
                (() => catalog.DeleteCommand.ExecuteAsync(null), "Supprimer «\u00A0Rome\u00A0»\u00A0?"),
                (() => category.AddItemCommand.ExecuteAsync(null), "Ajouter un élément à Habits"),
                (() => category.DeleteCommand.ExecuteAsync(null), "Elle contient encore 2 éléments. Vous pourrez annuler juste après."),
            ];

            foreach ((Func<Task> ask, string title) in questions)
            {
                Task asked = ask();
                Assert.Superset(new HashSet<string> { title, "Annuler" }, Check(window));
                Assert.True(app.Get<IDialogService>().TryCancel());
                await asked;
            }

            window.Close();
        });
    }

    /// <summary>
    /// What a ViewModel says follows the language, whenever it was built.
    /// </summary>
    [Fact]
    public void WhatTheViewModelsSay_FollowsTheLanguage()
    {
        Localizer.Current = AppLanguage.English;
        using TempApp app = new();
        app.AddCatalog(Rome);

        _fixture.RunAsync(async () =>
        {
            await app.Get<ShellViewModel>().InitializeAsync();
            CatalogCardViewModel card = app.Get<CatalogsPageViewModel>().Cards[0];
            PickItemsPageViewModel picker = app.Get<PickItemsPageViewModel>();
            Assert.Equal(
                ("2 items", "Delete", "New list", "Create"),
                (card.ItemCountText, card.DeleteLabel, picker.Title, picker.ConfirmText));

            Localizer.Current = AppLanguage.French;

            Assert.Equal(
                ("2 éléments", "Supprimer", "Nouvelle liste", "Créer"),
                (card.ItemCountText, card.DeleteLabel, picker.Title, picker.ConfirmText));
            Assert.Equal("Exporter la liste", StorageFilePicker.CreateSaveOptions("a.json").Title);
            Assert.Equal("Liste JSON", StorageFilePicker.CreateOpenOptions().FileTypeFilter![0].Name);
            Assert.StartsWith("Le catalogue n’a pas pu être créé", ListActionWording.Catalogs.CreateFailed, StringComparison.Ordinal);
        });
    }

    private static async Task<Window> ShowAsync(TempApp app)
    {
        ShellView shell = App.CreateShell(app.Services);
        Window window = new() { Width = 320, Height = 640, Content = shell };
        window.Show();
        await app.Get<ShellViewModel>().InitializeAsync();

        return window;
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
