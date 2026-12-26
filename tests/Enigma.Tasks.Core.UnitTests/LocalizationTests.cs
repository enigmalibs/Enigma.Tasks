using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The two languages of what this library says.
/// </summary>
[Collection(LanguageCollection.Name)]
public sealed class LocalizationTests : IDisposable
{
    /// <summary>
    /// Back to English, for the tests that come after.
    /// </summary>
    public void Dispose() => new LanguageSwitcher().Use(AppLanguage.English);

    [Fact]
    public void EveryText_IsInBothLanguages()
        => Assert.Empty(BilingualTexts.Check(typeof(CoreText)));

    [Fact]
    public void Text_IsInTheCurrentLanguage_EnglishToStartWith()
    {
        Assert.Equal(AppLanguage.English, Localizer.Current);
        Assert.Equal("Yes : \"no\"", Localizer.Text("Yes : \"no\"", "Oui"));

        new LanguageSwitcher().Use(AppLanguage.French);
        Assert.Equal("Oui", Localizer.Text("Yes", "Oui"));
    }

    /// <summary>
    /// The spaces French puts before these signs and inside its quotation marks do not break a line; the
    /// others do, and an address is left alone.
    /// </summary>
    [Theory]
    [InlineData("Attendu : « # Titre » ; quoi ?", "Attendu\u00A0: «\u00A0# Titre\u00A0»\u00A0; quoi\u00A0?")]
    [InlineData("Supprimer « A » et « B » !", "Supprimer «\u00A0A\u00A0» et «\u00A0B\u00A0»\u00A0!")]
    [InlineData("Host=… postgres://a:b", "Host=… postgres://a:b")]
    public void Text_KeepsFrenchSignsWithTheirWord(string written, string shown)
    {
        new LanguageSwitcher().Use(AppLanguage.French);

        Assert.Equal(shown, Localizer.Text("English", written));
    }

    /// <summary>
    /// "0 lists" in English, "0 liste" in French.
    /// </summary>
    [Theory]
    [InlineData(0, "many", "une")]
    [InlineData(1, "one", "une")]
    [InlineData(2, "many", "plusieurs")]
    public void Count_FollowsEachLanguagesPlural(int count, string english, string french)
    {
        Assert.Equal(english, Localizer.Count(count, "one", "many", "une", "plusieurs"));

        new LanguageSwitcher().Use(AppLanguage.French);
        Assert.Equal(french, Localizer.Count(count, "one", "many", "une", "plusieurs"));
    }

    [Fact]
    public void InFrench_ARefusedFile_SaysWhyInFrench_WithTheSameCode()
    {
        new LanguageSwitcher().Use(AppLanguage.French);

        using JsonDocument document = JsonDocument.Parse("""{ "categories": [ { "name": "A", "items": [ {} ] } ] }""");
        ListValidationError error = Assert.Single(ListValidator.Validate(document.RootElement).Errors);

        Assert.Equal(("item-text-missing", "L’élément 1 de la catégorie 1 n’a pas de texte."), (error.Code, error.Message));
    }

    [Fact]
    public void InFrench_TheDatabasesAndTheConnection_SpeakFrench()
    {
        new LanguageSwitcher().Use(AppLanguage.French);

        Assert.StartsWith("Cette base de données n’a pas encore les tables", PostgresDatabase.CheckVersion(null), StringComparison.Ordinal);
        Assert.Equal("Le serveur n’a pas répondu à temps.", PostgresConnectionTester.Describe(new TimeoutException()).Message);
        Assert.Equal("Saisissez votre nom.", Profiles.Check(" "));
    }

    /// <summary>
    /// The names given from now on; the one stored in the database is no word of the interface.
    /// </summary>
    [Fact]
    public async Task InFrench_NewNames_AreInFrench()
    {
        new LanguageSwitcher().Use(AppLanguage.French);
        using TempWorkspace workspace = new();
        WorkspaceEntry entry = await workspace.Store.CreateAsync("Vacances", TestContext.Current.CancellationToken);

        WorkspaceEntry copy = await workspace.Store.DuplicateAsync(entry, TestContext.Current.CancellationToken);

        Assert.Equal("Vacances (copie)", copy.List.Name);
        Assert.Equal(
            ("Nouvelle liste", "Nouvelle catégorie", "Sans catégorie"),
            (ListSchema.DefaultListName, ListSchema.DefaultCategoryName, ListSchema.LooseCategoryName));
        Assert.Equal(("liste.json", "Sauvegarde Enigma.Tasks.json"), (ListFileName.Suggest("…"), BackupFile.SuggestedName));
        Assert.Equal("Me", Profiles.Local);
    }

    /// <summary>
    /// A settings file written before there was a choice, then the choice.
    /// </summary>
    [Fact]
    public async Task TheLanguage_IsEnglishUntilChosen_AndIsKept()
    {
        using TempWorkspace workspace = new();
        await File.WriteAllTextAsync(workspace.Settings.SettingsPath, """{ "theme": "Light" }""", TestContext.Current.CancellationToken);
        Assert.Null(await workspace.Settings.LoadAsync(TestContext.Current.CancellationToken));
        Assert.Equal((ThemePreference.Light, AppLanguage.English), (workspace.Settings.Current.Theme, workspace.Settings.Current.Language));

        await workspace.Settings.UpdateAsync(settings => settings with { Language = AppLanguage.French }, TestContext.Current.CancellationToken);

        SettingsService reopened = new(workspace.Location);
        Assert.Null(await reopened.LoadAsync(TestContext.Current.CancellationToken));
        Assert.Equal(AppLanguage.French, reopened.Current.Language);
        Assert.Contains(
            "\"language\": \"French\"",
            await File.ReadAllTextAsync(workspace.Settings.SettingsPath, TestContext.Current.CancellationToken),
            StringComparison.Ordinal);
    }
}
