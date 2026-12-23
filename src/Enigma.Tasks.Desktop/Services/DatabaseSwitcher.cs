using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IDatabaseSwitcher"/>, over the setting and the two services the pages observe.
/// </summary>
public sealed class DatabaseSwitcher : IDatabaseSwitcher
{
    private readonly ISettingsService _settings;
    private readonly IActiveListService _lists;
    private readonly IActiveCatalogService _catalogs;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which database is in use.</param>
    /// <param name="lists">The lists.</param>
    /// <param name="catalogs">The catalogs.</param>
    public DatabaseSwitcher(ISettingsService settings, IActiveListService lists, IActiveCatalogService catalogs)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(catalogs);

        _settings = settings;
        _lists = lists;
        _catalogs = catalogs;
    }

    /// <inheritdoc />
    public DatabaseKind Current => _settings.Current.Database;

    /// <inheritdoc />
    public async Task FlushAsync(CancellationToken cancellationToken = default)
    {
        await _lists.FlushAsync(cancellationToken);
        await _catalogs.FlushAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string?> ReloadAsync(CancellationToken cancellationToken = default)
    {
        Clear();

        try
        {
            // Not a plain reload: a list made while a slow server answers would be missing from it.
            await _lists.RefreshAsync(cancellationToken);
            await _catalogs.RefreshAsync(cancellationToken);

            return null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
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
        await FlushAsync(cancellationToken);

        string? notRemembered = null;

        try
        {
            await _settings.UpdateAsync(settings => settings with { Database = kind }, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The choice holds until the application is closed; only the file could not be written.
            notRemembered = exception.Message;
        }

        return await ReloadAsync(cancellationToken) ?? notRemembered;
    }

    private void Clear()
    {
        _lists.Clear();
        _catalogs.Clear();
    }
}
