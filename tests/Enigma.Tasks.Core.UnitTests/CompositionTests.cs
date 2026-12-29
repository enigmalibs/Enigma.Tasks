using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The lists and the catalogs are the same classes twice, so what each of them gets is worth a look.
/// </summary>
public sealed class CompositionTests
{
    [Fact]
    public async Task AChangedCatalog_IsWrittenAsACatalog_ByASchedulerOfItsOwn()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ManualTime time = new();
        using TempCore core = new(services => services.AddSingleton<TimeProvider>(time));
        IActiveCatalogService catalogs = core.Get<IActiveCatalogService>();
        WorkspaceEntry catalog = await core.Get<ICatalogStore>().CreateAsync("Before", cancellationToken);
        catalogs.Track(catalog);

        catalog.List.Name = "After";
        catalogs.Touch(catalog);

        Assert.True(core.Get<IServiceProvider>().GetRequiredKeyedService<SaveScheduler>(ListKind.Catalog).HasPending);
        Assert.False(core.Get<SaveScheduler>().HasPending);

        await catalogs.FlushAsync(cancellationToken);
        Assert.Equal(["After"], (await core.Get<ICatalogStore>().LoadAsync(cancellationToken)).Select(entry => entry.List.Name));
        Assert.Empty(await core.Get<IWorkspaceStore>().LoadAsync(cancellationToken));
    }

    [Fact]
    public async Task TheContainer_DisposesOfBothSchedulers()
    {
        ManualTime time = new();
        TempCore core = new(services => services.AddSingleton<TimeProvider>(time));

        using (core)
        {
            core.Get<IActiveListService>().Touch(await core.Get<IWorkspaceStore>().CreateAsync("A list", TestContext.Current.CancellationToken));
            core.Get<IActiveCatalogService>().Touch(await core.Get<ICatalogStore>().CreateAsync("A catalog", TestContext.Current.CancellationToken));
            Assert.Equal(2, time.Waiting);
        }

        Assert.Equal(0, time.Waiting);
    }
}
