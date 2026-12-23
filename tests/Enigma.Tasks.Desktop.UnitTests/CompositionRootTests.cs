using System;
using System.Linq;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Navigation;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.Services.Secrets;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Enigma.Tasks.Desktop.Views;
using Enigma.Tasks.Desktop.Views.Pages;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Remote;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The container: everything the shell asks for can actually be built.
/// </summary>
/// <remarks>
/// Resolution only — nothing here reads or writes a file, so the real settings file and the real
/// workspace folder are never touched. It runs on the headless platform because building the
/// window, the pages and the navigation rail's icon geometry all need one.
/// </remarks>
[Collection(HeadlessCollection.Name)]
public sealed class CompositionRootTests
{
    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public CompositionRootTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void EveryServiceTheShellNeeds_CanBeResolved()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = BuildProvider();

            // The model layer.
            Assert.NotNull(provider.GetRequiredService<ListOperations>());
            Assert.NotNull(provider.GetRequiredService<ListJsonSerializer>());
            Assert.NotNull(provider.GetRequiredService<MarkdownListSerializer>());
            Assert.NotNull(provider.GetRequiredService<ListTextReader>());
            Assert.NotNull(provider.GetRequiredService<ISettingsService>());
            Assert.IsType<ActiveListRepository>(provider.GetRequiredService<IListRepository>());
            Assert.NotNull(provider.GetRequiredService<IWorkspaceInitializer>());
            Assert.NotNull(provider.GetRequiredService<IWorkspaceStore>());
            Assert.NotNull(provider.GetRequiredService<SaveScheduler>());
            Assert.NotNull(provider.GetRequiredService<ISecretStore>());
            Assert.NotNull(provider.GetRequiredService<IRemoteConnectionTester>());
            Assert.NotNull(provider.GetRequiredService<IRemoteDatabaseService>());
            Assert.NotNull(provider.GetRequiredService<IBackupService>());

            // The six services the control library ships no registration for.
            Assert.NotNull(provider.GetRequiredService<INavigationService>());
            Assert.NotNull(provider.GetRequiredService<IContentDialogService>());
            Assert.NotNull(provider.GetRequiredService<IOverlayService>());
            Assert.NotNull(provider.GetRequiredService<IInfoBarService>());
            Assert.NotNull(provider.GetRequiredService<IFileDialogService>());
            Assert.NotNull(provider.GetRequiredService<IFolderDialogService>());

            // The shell.
            Assert.NotNull(provider.GetRequiredService<IActiveListService>());
            Assert.NotNull(provider.GetRequiredService<IShellNavigation>());
            Assert.NotNull(provider.GetRequiredService<MainWindow>());
            Assert.NotNull(provider.GetRequiredService<MainWindowViewModel>());

            // The pages, both halves.
            Assert.NotNull(provider.GetRequiredService<ChecklistPageView>());
            Assert.NotNull(provider.GetRequiredService<ListsPageView>());
            Assert.NotNull(provider.GetRequiredService<CatalogsPageView>());
            Assert.NotNull(provider.GetRequiredService<PickItemsPageView>());
            Assert.NotNull(provider.GetRequiredService<SettingsPageView>());
            Assert.NotNull(provider.GetRequiredService<ChecklistPageViewModel>());
            Assert.NotNull(provider.GetRequiredService<ListsPageViewModel>());
            Assert.NotNull(provider.GetRequiredService<CatalogsPageViewModel>());
            Assert.NotNull(provider.GetRequiredService<PickItemsPageViewModel>());
            Assert.NotNull(provider.GetRequiredService<SettingsPageViewModel>());
            Assert.NotNull(provider.GetRequiredService<DatabaseViewModel>());
        });
    }

    [Fact]
    public void ThePasswordStore_IsTheSystemsOwn()
    {
        using ServiceProvider provider = BuildProvider();

        ISecretStore store = provider.GetRequiredService<ISecretStore>();

        if (OperatingSystem.IsLinux())
        {
            Assert.IsType<SecretToolSecretStore>(store);
        }
        else if (OperatingSystem.IsWindows())
        {
            Assert.IsType<FileSecretStore>(store);
        }
        else
        {
            Assert.IsType<NoSecretStore>(store);
        }
    }

    [Fact]
    public void PageViewsAreTransientAndTheirViewModelsAreNot()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = BuildProvider();

            Assert.NotSame(
                provider.GetRequiredService<ListsPageView>(),
                provider.GetRequiredService<ListsPageView>());
            Assert.Same(
                provider.GetRequiredService<ListsPageViewModel>(),
                provider.GetRequiredService<ListsPageViewModel>());
        });
    }

    [Fact]
    public void TheRailOffersThePagesWithTheSettingsOneInTheFooter()
    {
        _avalonia.Run(() =>
        {
            using ServiceProvider provider = BuildProvider();

            INavigationService navigation = provider.GetRequiredService<IShellNavigation>().Service;

            Assert.Equal(["Checklist", "Lists", "Catalogs"], navigation.Items.Select(item => item.Header));
            Assert.Equal(["Settings"], navigation.FooterItems.Select(item => item.Header));
            Assert.All(navigation.Items, item => Assert.NotNull(item.IconData));
        });
    }

    private static ServiceProvider BuildProvider()
    {
        ServiceCollection services = [];

        // The application gets logging from the host builder; a bare collection has to be given
        // it, or every ILogger<T> dependency is unresolvable.
        services.AddLogging();
        global::Enigma.Tasks.Desktop.App.ConfigureServices(services);

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
