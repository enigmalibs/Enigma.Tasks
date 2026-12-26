using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.ViewModels.Pages;
using Enigma.Tasks.Mobile.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// The container the application starts from: everything resolves, and the lifetimes are the ones
/// the activity re-creation story depends on.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CompositionRootTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void BuildHost_ResolvesEveryServiceAndViewModel()
    {
        using IHost host = App.BuildHost();

        Assert.NotNull(host.Services.GetRequiredService<ISettingsService>());
        Assert.IsType<ActiveListRepository>(host.Services.GetRequiredService<IListRepository>());
        Assert.NotNull(host.Services.GetRequiredService<IWorkspaceInitializer>());
        Assert.NotNull(host.Services.GetRequiredService<IWorkspaceStore>());
        Assert.NotNull(host.Services.GetRequiredService<IActiveListService>());
        Assert.NotNull(host.Services.GetRequiredService<INavigationService>());
        Assert.NotNull(host.Services.GetRequiredService<ShellViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ListsPageViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ICatalogStore>());
        Assert.NotNull(host.Services.GetRequiredService<IActiveCatalogService>());
        Assert.NotNull(host.Services.GetRequiredService<CatalogsPageViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<CatalogPageViewModel>());
        Assert.NotNull(host.Services.GetRequiredService<ISecretStore>());
        Assert.NotNull(host.Services.GetRequiredService<IRemoteConnectionTester>());
        Assert.NotNull(host.Services.GetRequiredService<IRemoteDatabaseService>());
        Assert.NotNull(host.Services.GetRequiredService<IBackupService>());
    }

    [Fact]
    public async Task TheRemoteDatabase_WhenChosenAndNotSetUp_IsAnError_NotTheLocalLists()
    {
        using TempApp app = new(TempApp.KeepRealRemote);
        app.AddList("""{ "name": "Local", "categories": [] }""");
        app.WriteSettings("""{ "database": "Remote" }""");
        Assert.Null(await app.Get<ISettingsService>().LoadAsync(TestContext.Current.CancellationToken));

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(
            () => app.Get<IWorkspaceStore>().LoadAsync(TestContext.Current.CancellationToken));

        Assert.Equal(
            "The remote database is not set up, or its password has to be entered again: see the settings.",
            refusal.Message);
        Assert.Empty(await app.Get<IWorkspaceInitializer>().InitializeAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>
    /// The catalogs get services of their own — never the lists' instances behind another name.
    /// </summary>
    [Fact]
    public void CatalogServices_AreNotTheListServices()
    {
        using TempApp app = new();

        Assert.NotSame(app.Get<IActiveListService>(), app.Get<IActiveCatalogService>());
        Assert.NotSame(app.Get<IListActions>(), app.Get<ICatalogActions>());
        Assert.NotSame(app.Get<IListEditor>(), app.Get<ICatalogEditor>());
        Assert.NotSame(app.Get<IWorkspaceStore>(), app.Get<ICatalogStore>());
    }

    [Fact]
    public void PageFactory_BuildsTheCatalogPages()
    {
        using TempApp app = new();

        fixture.Run(() =>
        {
            Assert.IsType<CatalogsPageViewModel>(app.Get<IPageFactory>().Create(ShellPage.Catalogs).DataContext);
            Assert.IsType<CatalogPageViewModel>(app.Get<IPageFactory>().Create(ShellPage.Catalog).DataContext);
        });
    }

    [Fact]
    public void PageFactory_BuildsTheRemoteDatabasePage()
    {
        using TempApp app = new();

        fixture.Run(() =>
        {
            Assert.IsType<RemoteDatabasePageViewModel>(app.Get<IPageFactory>().Create(ShellPage.RemoteDatabase).DataContext);
        });
    }

    [Fact]
    public void WhatThePlatformRegisters_WinsOverTheApplicationsOwn()
    {
        RecordingSecretStore platforms = new();
        ServiceCollection services = new();
        App.ConfigureServices(services, collection => collection.AddSingleton<ISecretStore>(platforms));

        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Same(platforms, provider.GetRequiredService<ISecretStore>());
    }

    [Fact]
    public void Defaults_KeepTheListsAndCatalogsInThePrivateDataFolder()
    {
        using IHost host = App.BuildHost();

        DataLocation location = host.Services.GetRequiredService<DataLocation>();
        string data = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Enigma.MobileTasks");

        // The folder of the versions before this repository: an update must find its data again.
        Assert.Equal(Path.Combine(data, "tasks.db"), location.DatabasePath);
        Assert.Equal(Path.Combine(data, "settings.json"), location.SettingsPath);
        Assert.Equal(Path.Combine(data, "lists"), location.LegacyListsPath);
        Assert.Equal(Path.Combine(data, "catalogs"), location.LegacyCatalogsPath);
    }

    [Fact]
    public void DialogAndNotificationServices_AreOneInstanceBehindTwoTypes()
    {
        using TempApp app = new();

        Assert.Same(app.Get<DialogService>(), app.Get<IDialogService>());
        Assert.Same(app.Get<NotificationService>(), app.Get<INotificationService>());
    }

    /// <summary>
    /// Views are rebuilt for every activity; ViewModels outlive them.
    /// </summary>
    [Fact]
    public void Views_AreTransientAndViewModelsSingletons()
    {
        using TempApp app = new();

        fixture.Run(() =>
        {
            Assert.NotSame(app.Get<ShellView>(), app.Get<ShellView>());
            Assert.Same(app.Get<ShellViewModel>(), app.Get<ShellViewModel>());

            Page first = app.Get<IPageFactory>().Create(ShellPage.Lists);
            Page second = app.Get<IPageFactory>().Create(ShellPage.Lists);

            Assert.NotSame(first, second);
            Assert.Same(first.DataContext, second.DataContext);
            Assert.IsType<ListsPageViewModel>(first.DataContext);
        });
    }
}
