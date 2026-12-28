using System;
using System.Threading;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// Says whether the remote database answers, and why not.
/// </summary>
/// <remarks>
/// It is about the connection in use: another one, or the lists of this device, and the failure of the former one means
/// nothing any more.
/// </remarks>
public sealed class ServerStatus
{
    /// <summary>
    /// How long a server that just failed is not asked again. The lists and the catalogs are read one after the other:
    /// waiting for the same silence twice would tell nobody anything.
    /// </summary>
    internal static readonly TimeSpan Respite = TimeSpan.FromSeconds(2);

    private readonly ISettingsService _settings;
    private readonly TimeProvider _time;
    private readonly Lock _gate = new();
    private Failure? _failure;
    private string? _announced;

    /// <summary>
    /// Initialises a new instance. As long as the server was not asked, it is not known to fail.
    /// </summary>
    /// <param name="settings">Say which database is in use, and over which connection.</param>
    /// <param name="time">The clock.</param>
    public ServerStatus(ISettingsService settings, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(time);

        _settings = settings;
        _time = time;
        _settings.Changed += (_, _) => Announce();
    }

    /// <summary>
    /// Occurs when the application goes offline, comes back, or stays offline for another reason.
    /// </summary>
    /// <remarks>It is raised on whichever thread found out.</remarks>
    public event EventHandler? Changed;

    /// <summary>
    /// Gets a value indicating whether the lists on screen are those of the copy, for want of an answer.
    /// </summary>
    public bool IsOffline => Current is not null;

    /// <summary>
    /// Gets why the server gave no answer, in a sentence, or <see langword="null"/> when nothing is wrong.
    /// </summary>
    public string? Reason => Current?.Exception.Message;

    /// <summary>
    /// Gets a value indicating whether what is wrong may end by itself, so that asking again now and then makes sense.
    /// </summary>
    public bool MayEnd => Current?.Exception is ServerUnavailableException;

    private Failure? Current
        => _settings.Current is { Database: DatabaseKind.Remote } settings
            ? Find(ServerCopy.ScopeOf(settings.RemoteDatabase))
            : null;

    /// <summary>
    /// Gets how a server failed the last time it was asked.
    /// </summary>
    /// <param name="scope">Whose lists were asked for.</param>
    /// <returns>The failure, or <see langword="null"/> when it answered or was not asked.</returns>
    internal ListStorageException? FailureOf(string scope) => Find(scope)?.Exception;

    /// <summary>
    /// Gets how a server failed, when that was a moment ago.
    /// </summary>
    /// <param name="scope">Whose lists were asked for.</param>
    /// <returns>The failure, or <see langword="null"/> when it is time to ask again.</returns>
    internal ListStorageException? RecentFailureOf(string scope)
        => Find(scope) is { } failure && _time.GetElapsedTime(failure.At) < Respite ? failure.Exception : null;

    /// <summary>
    /// Notes that nothing is known to be wrong: the server answered, or it is to be reached in another way from now on.
    /// </summary>
    internal void Reset()
    {
        lock (_gate)
        {
            _failure = null;
        }

        Announce();
    }

    /// <summary>
    /// Notes that a server gave no answer.
    /// </summary>
    /// <param name="scope">Whose lists were asked for.</param>
    /// <param name="exception">How it failed.</param>
    /// <returns><see langword="true"/> when that is news.</returns>
    internal bool Failed(string scope, ListStorageException exception)
    {
        bool isNews;

        lock (_gate)
        {
            isNews = _failure is not { } known || known.Scope != scope || known.Exception.Message != exception.Message;
            _failure = new Failure(scope, exception, _time.GetTimestamp());
        }

        Announce();

        return isNews;
    }

    private Failure? Find(string? scope)
    {
        lock (_gate)
        {
            return _failure is { } failure && failure.Scope == scope ? failure : null;
        }
    }

    private void Announce()
    {
        string? reason = Reason;

        lock (_gate)
        {
            if (reason == _announced)
            {
                return;
            }

            _announced = reason;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// The last time a server gave no answer.
    /// </summary>
    private sealed record Failure(string Scope, ListStorageException Exception, long At);
}
