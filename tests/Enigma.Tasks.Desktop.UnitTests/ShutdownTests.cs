using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Operations;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Desktop.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The way out: what was changed a moment ago is written, and the process ends.
/// </summary>
/// <remarks>
/// The exit runs on the user interface's thread, which no longer processes what is posted to it. A thread of
/// its own with such a context stands in for it: a mistake then fails the test, instead of blocking the one
/// thread every headless test shares.
/// </remarks>
public sealed class ShutdownTests : IDisposable
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    private readonly string _folder = Directory.CreateTempSubdirectory("enigma-tasks-exit-tests").FullName;

    /// <inheritdoc />
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task LeavingRightAfterAChange_WritesItAndReturns()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        IHost host = BuildHost();
        IActiveListService lists = host.Services.GetRequiredService<IActiveListService>();
        IActiveCatalogService catalogs = host.Services.GetRequiredService<IActiveCatalogService>();
        WorkspaceEntry list = await host.Services.GetRequiredService<IWorkspaceStore>().CreateAsync("Trip", cancellationToken);
        WorkspaceEntry catalog = await host.Services.GetRequiredService<ICatalogStore>().CreateAsync("Camping", cancellationToken);

        bool returned = RunOnAThreadThatNoLongerPumps(() =>
        {
            // Well within the delay of a save.
            ListOperations.RenameList(list.List, "Holiday");
            lists.Touch(list);
            ListOperations.RenameList(catalog.List, "Hiking");
            catalogs.Touch(catalog);

            App.Shutdown(host);
        });

        Assert.True(returned, "The application did not leave: something waits for the thread that is blocked.");

        SqlListRepository stored = new(new SqliteDatabase(Path.Combine(_folder, "tasks.db")));
        Assert.Equal("Holiday", (await stored.GetAllAsync(ListKind.List, cancellationToken)).Single().List.Name);
        Assert.Equal("Hiking", (await stored.GetAllAsync(ListKind.Catalog, cancellationToken)).Single().List.Name);
    }

    [Fact]
    public void LeavingWithNothingToWrite_EndsTheHost()
    {
        IHost host = BuildHost();
        IHostApplicationLifetime lifetime = host.Services.GetRequiredService<IHostApplicationLifetime>();

        Assert.True(RunOnAThreadThatNoLongerPumps(() => App.Shutdown(host)));

        Assert.True(lifetime.ApplicationStopped.IsCancellationRequested);
        Assert.Throws<ObjectDisposedException>(() => host.Services.GetService<IWorkspaceStore>());
    }

    /// <summary>
    /// Builds and starts the application's own host, over a folder of its own.
    /// </summary>
    private IHost BuildHost()
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        App.ConfigureServices(builder.Services);
        builder.Services.AddSingleton(new DataLocation(
            Path.Combine(_folder, "settings.json"),
            Path.Combine(_folder, "tasks.db"),
            Path.Combine(_folder, "lists")));

        IHost host = builder.Build();
        host.Start();

        return host;
    }

    /// <summary>
    /// Runs something on a thread that keeps what is posted to it and never runs it.
    /// </summary>
    /// <param name="action">What to run.</param>
    /// <returns>Whether it came to an end.</returns>
    private static bool RunOnAThreadThatNoLongerPumps(Action action)
    {
        Exception? failure = null;

        Thread thread = new(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DeadContext());

            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        })
        {
            IsBackground = true,
        };

        thread.Start();
        bool returned = thread.Join(Limit);
        Assert.Null(failure);

        return returned;
    }

    private sealed class DeadContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
        }
    }
}
