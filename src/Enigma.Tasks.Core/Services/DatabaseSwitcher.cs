using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Settings;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Default <see cref="IDatabaseSwitcher"/>, over the setting and the two services the pages observe. Every
/// await comes back to the caller's thread, which is the UI's.
/// </summary>
public sealed class DatabaseSwitcher : IDatabaseSwitcher
{
    private readonly ISettingsService _settings;
    private readonly IActiveListService _lists;
    private readonly IActiveCatalogService _catalogs;
    private readonly ILogger<DatabaseSwitcher> _logger;
    private readonly IOpenPages? _pages;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which database is in use.</param>
    /// <param name="lists">The lists.</param>
    /// <param name="catalogs">The catalogs.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    /// <param name="pages">Leaves the pages opened on the other database; an application may have none.</param>
    public DatabaseSwitcher(
        ISettingsService settings,
        IActiveListService lists,
        IActiveCatalogService catalogs,
        ILogger<DatabaseSwitcher> logger,
        IOpenPages? pages = null)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(logger);

        _settings = settings;
        _lists = lists;
        _catalogs = catalogs;
        _logger = logger;
        _pages = pages;
    }

    /// <inheritdoc />
    public DatabaseKind Current => _settings.Current.Database;

    /// <inheritdoc />
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await _lists.FlushAsync(cancellationToken).ConfigureAwait(true);
        await _catalogs.FlushAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public async Task<string?> ReloadAsync(CancellationToken cancellationToken = default)
    {
        Clear();

        if (_pages is not null)
        {
            await _pages.LeaveAsync().ConfigureAwait(true);
        }

        try
        {
            // Not a plain reload: a list made while a slow server answers would be missing from it.
            await _lists.RefreshAsync(cancellationToken).ConfigureAwait(true);
            await _catalogs.RefreshAsync(cancellationToken).ConfigureAwait(true);

            return null;
        }
        catch (Exception exception) when (exception.IsExpected)
        {
            _logger.LogFailure(exception, "Reading the database");

            // The lists may have been read and the catalogs not: half a database would be misleading.
            Clear();

            return exception.Message;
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
        Clear();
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
            notRemembered = exception.Message;
        }

        return await ReloadAsync(cancellationToken).ConfigureAwait(true) ?? notRemembered;
    }

    private void Clear()
    {
        _lists.Clear();
        _catalogs.Clear();
    }
}
