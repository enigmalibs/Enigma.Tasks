using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage.Offline;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="IDatabaseSwitcher"/>, over the setting and the library the pages observe. Every
/// await comes back to the caller's thread, which is the UI's.
/// </summary>
public sealed class DatabaseSwitcher : IDatabaseSwitcher
{
    private readonly ISettingsService _settings;
    private readonly Library _library;
    private readonly ServerStatus _status;
    private readonly ILogger<DatabaseSwitcher> _logger;
    private readonly IOpenPages? _pages;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which database is in use.</param>
    /// <param name="library">The lists and the catalogs.</param>
    /// <param name="status">Says whether they came from the server.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    /// <param name="pages">Leaves the pages opened on the other database; an application may have none.</param>
    public DatabaseSwitcher(
        ISettingsService settings,
        Library library,
        ServerStatus status,
        ILogger<DatabaseSwitcher> logger,
        IOpenPages? pages = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(library);
        ArgumentNullException.ThrowIfNull(status);
        ArgumentNullException.ThrowIfNull(logger);

        _settings = settings;
        _library = library;
        _status = status;
        _logger = logger;
        _pages = pages;
    }

    /// <inheritdoc />
    public DatabaseKind Current => _settings.Current.Database;

    /// <inheritdoc />
    public Task FlushAsync(CancellationToken cancellationToken = default) => _library.FlushAsync(cancellationToken);

    /// <inheritdoc />
    public async Task<string?> ReloadAsync(CancellationToken cancellationToken = default)
    {
        _library.Clear();

        if (_pages is not null)
        {
            await _pages.LeaveAsync().ConfigureAwait(true);
        }

        try
        {
            await _library.ShowKeptAsync(cancellationToken).ConfigureAwait(true);

            // Not a plain reload: a list made while a slow server answers would be missing from it.
            await _library.RefreshAsync(cancellationToken).ConfigureAwait(true);

            // Without an answer, the lists are those of the copy: they stay, and the reason is worth knowing.
            return _status.Reason;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the database");

            // The lists may have been read and the catalogs not: half a database would be misleading.
            _library.Clear();

            return exception.Explanation;
        }
    }

    /// <inheritdoc />
    public async Task<string?> UseAsync(DatabaseKind kind, CancellationToken cancellationToken = default)
    {
        if (kind == Current)
        {
            return null;
        }

        // Emptied before anything is awaited. A list that stayed on screen could still be changed, and the
        // change would be saved to the database it does not come from.
        _library.Clear();
        await FlushAsync(cancellationToken).ConfigureAwait(true);

        string? notRemembered = null;

        try
        {
            await _settings.UpdateAsync(settings => settings with { Database = kind }, cancellationToken).ConfigureAwait(true);
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            // The choice holds until the application is closed; only the file could not be written.
            _logger.LogFailure(exception, "Remembering which database is in use");
            notRemembered = exception.Explanation;
        }

        return await ReloadAsync(cancellationToken).ConfigureAwait(true) ?? notRemembered;
    }
}
