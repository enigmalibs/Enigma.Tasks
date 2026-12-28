using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Offline;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Core.Workspace;
using Enigma.Tasks.Tests.Shared;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The lists are there before the server answers, and up to date again once it does, without a gesture.
/// </summary>
public sealed class ReconnectorTests : IDisposable
{
    private const string NoNetwork = "The server could not be reached.";

    private readonly ManualTime _time = new();
    private readonly TempCore _core;
    private int _attempts;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ReconnectorTests() => _core = new TempCore(services => services.AddSingleton<TimeProvider>(_time));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Library Library => _core.Get<Library>();

    private Reconnector Reconnector => _core.Get<Reconnector>();

    private ServerStatus Status => _core.Get<ServerStatus>();

    /// <inheritdoc />
    public void Dispose() => _core.Dispose();

    [Fact]
    public async Task AtTheStart_TheListsAreThereBeforeASlowServerAnswers()
    {
        await KeepAsync();
        await _core.Server.InsertAsync("new", ListKind.List, new TaskList("New"), Token);
        TaskCompletionSource answer = new();
        _core.RemoteRepository.ReadGate = answer.Task;

        await Library.LoadAsync(Token);

        Assert.True(Library.IsKept);
        Assert.Equal(["Trip"], Names());

        Task refreshing = Library.RefreshAsync(Token);
        Assert.Equal(["Trip"], Names());
        answer.SetResult();
        await refreshing;
        Assert.Equal(["New", "Trip"], Names());
    }

    /// <summary>
    /// The first time, and with the local database: there is no copy to show.
    /// </summary>
    [Fact]
    public async Task WithoutACopy_TheListsAreReadAtTheStart()
    {
        await _core.Store.CreateAsync("Here", Token);
        await Library.LoadAsync(Token);
        Assert.False(Library.IsKept);
        Assert.Equal(["Here"], Names());

        await _core.Server.InsertAsync("trip", ListKind.List, new TaskList("Trip"), Token);
        await ConnectAsync();
        await Library.LoadAsync(Token);
        Assert.False(Library.IsKept);
        Assert.Equal(["Trip"], Names());
    }

    [Fact]
    public async Task OnceTheServerAnswersAgain_TheListsAreUpToDate_WithoutAGesture()
    {
        await KeepAsync();
        await Library.LoadAsync(Token);
        Start();
        await _core.Server.InsertAsync("new", ListKind.List, new TaskList("New"), Token);
        _core.RemoteRepository.Failure = NoNetwork;
        await Library.RefreshAsync(Token);

        await PassAsync(attempts: 1);
        Assert.True(Status.IsOffline);
        Assert.Equal(["Trip"], Names());

        _core.RemoteRepository.Failure = null;
        await PassAsync(attempts: 2);
        await Eventually.IsTrueAsync(() => !Status.IsOffline && Names().Length == 2, "the lists were read");
        Assert.Equal(["New", "Trip"], Names());

        // Nothing is asked for any more, and nothing waits to be.
        Assert.Equal(0, _time.Waiting);
        int calls = _core.RemoteRepository.Calls;
        _time.Advance(10 * Reconnector.Interval);
        Assert.Equal((2, calls), (_attempts, _core.RemoteRepository.Calls));

        // It goes again, and so does this.
        _core.RemoteRepository.Failure = NoNetwork;
        await Library.RefreshAsync(Token);
        await PassAsync(attempts: 3);
        Assert.Empty(_core.Reported);
    }

    /// <summary>
    /// Asking again would change nothing, and some servers lock out whoever insists.
    /// </summary>
    [Fact]
    public async Task APasswordThatIsRefused_IsNotTriedAgain()
    {
        await KeepAsync();
        await Library.LoadAsync(Token);
        Start();
        _core.RemoteRepository.Rejection = "The password was refused.";
        await Library.RefreshAsync(Token);

        Assert.Equal("The password was refused.", Status.Reason);
        Assert.False(Status.MayEnd);
        Assert.Equal(0, _time.Waiting);
    }

    [Fact]
    public async Task Stopped_ItAsksNothing_UntilItIsStartedAgain()
    {
        await KeepAsync();
        await Library.LoadAsync(Token);
        Start();
        _core.RemoteRepository.Failure = NoNetwork;
        await Library.RefreshAsync(Token);
        await ArmedAsync();

        Reconnector.Stop();
        await Eventually.IsTrueAsync(() => _time.Waiting == 0, "the wait was given up");
        _time.Advance(10 * Reconnector.Interval);
        Assert.Equal(0, _attempts);

        // Twice makes no difference.
        Start();
        Start();
        await PassAsync(attempts: 1);
        await ArmedAsync();
        Assert.Equal(1, _time.Waiting);
    }

    /// <summary>
    /// One attempt that fails in a way nobody expected must not be the last.
    /// </summary>
    [Fact]
    public async Task AnAttemptThatFails_IsLogged_AndTheNextOneIsMade()
    {
        await KeepAsync();
        await Library.LoadAsync(Token);
        InvalidOperationException bug = new("Object _x is null.");
        Reconnector.Start(_ => Interlocked.Increment(ref _attempts) == 1 ? throw bug : Task.CompletedTask);
        _core.RemoteRepository.Failure = NoNetwork;
        await Library.RefreshAsync(Token);

        await PassAsync(attempts: 1);
        await PassAsync(attempts: 2);

        Assert.Single(_core.Log.Entries, entry => entry.Exception == bug);
        Assert.Empty(_core.Reported);
    }

    /// <summary>
    /// The phone's lists page only reads the lists.
    /// </summary>
    [Fact]
    public async Task WhoeverFindsTheServerAgain_SendsWhatWaitsOfTheOtherKindToo()
    {
        await KeepAsync();
        await Library.LoadAsync(Token);
        _core.RemoteRepository.Failure = NoNetwork;
        await Library.RefreshAsync(Token);
        await _core.Get<ICatalogStore>().CreateAsync("Camping", Token);

        _core.RemoteRepository.Failure = null;
        _time.Advance(ServerStatus.Respite);
        await _core.Lists.RefreshAsync(Token);

        Assert.Equal("Camping", Assert.Single(await _core.Server.GetAllAsync(ListKind.Catalog, Token)).List.Name);
        Assert.False(Status.IsOffline);
    }

    [Fact]
    public async Task SwitchingToAServerThatIsSilent_ShowsTheCopy_AndSaysWhy()
    {
        await KeepAsync();
        await _core.Get<ISettingsService>().UpdateAsync(settings => settings with { Database = DatabaseKind.Local }, Token);
        IDatabaseSwitcher switcher = _core.Get<IDatabaseSwitcher>();
        TaskCompletionSource answer = new();
        _core.RemoteRepository.ReadGate = answer.Task;
        _core.RemoteRepository.Failure = NoNetwork;

        Task<string?> switching = switcher.UseAsync(DatabaseKind.Remote, Token);
        await Eventually.IsTrueAsync(() => Names().Length == 1, "the copy was shown");
        Assert.False(switching.IsCompleted);
        answer.SetResult();

        Assert.Equal(NoNetwork, await switching);
        Assert.Equal(["Trip"], Names());

        Assert.Null(await switcher.UseAsync(DatabaseKind.Local, Token));
        Assert.Empty(Names());
        Assert.False(Status.IsOffline);
    }

    /// <summary>
    /// Reads the remote database once, so that there is a copy of it. Nothing is on screen yet.
    /// </summary>
    private async Task KeepAsync()
    {
        await _core.Server.InsertAsync("trip", ListKind.List, new TaskList("Trip"), Token);
        await ConnectAsync();
        await _core.Store.LoadAsync(Token);
        await _core.Get<ICatalogStore>().LoadAsync(Token);
    }

    private Task ConnectAsync()
        => _core.Get<ISettingsService>().UpdateAsync(
            settings => settings with
            {
                Database = DatabaseKind.Remote,
                RemoteDatabase = new RemoteDatabaseSettings { Host = "h", Database = "d", Username = "u", ProfileName = "Jo" },
            },
            Token);

    private void Start()
        => Reconnector.Start(async token =>
        {
            Interlocked.Increment(ref _attempts);
            await Library.RefreshAsync(token);
        });

    /// <summary>
    /// Waits for the next attempt to be planned.
    /// </summary>
    private Task ArmedAsync() => Eventually.IsTrueAsync(() => _time.Waiting > 0, "another attempt was planned");

    /// <summary>
    /// Lets the time pass until the next attempt, and waits for it to begin.
    /// </summary>
    /// <param name="attempts">How many there are by then.</param>
    private async Task PassAsync(int attempts)
    {
        await ArmedAsync();
        _time.Advance(Reconnector.Interval);
        await Eventually.IsTrueAsync(() => Volatile.Read(ref _attempts) == attempts, "the server was asked again");
    }

    private string[] Names() => [.. _core.Lists.Entries.ToArray().Select(entry => entry.List.Name)];
}
