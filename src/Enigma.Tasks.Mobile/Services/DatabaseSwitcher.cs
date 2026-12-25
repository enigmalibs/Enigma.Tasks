using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Default <see cref="IDatabaseSwitcher"/>, over the setting and the two services the pages observe.
/// </summary>
public sealed class DatabaseSwitcher : IDatabaseSwitcher
{
    private readonly ISettingsService _settings;
    private readonly IActiveListService _lists;
    private readonly IActiveCatalogService _catalogs;
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Says which database is in use.</param>
    /// <param name="lists">The lists.</param>
    /// <param name="catalogs">The catalogs.</param>
    /// <param name="navigation">Leaves the pages opened on the other database.</param>
    public DatabaseSwitcher(
        ISettingsService settings,
        IActiveListService lists,
        IActiveCatalogService catalogs,
        INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(catalogs);
        ArgumentNullException.ThrowIfNull(navigation);

        _settings = settings;
        _lists = lists;
        _catalogs = catalogs;
        _navigation = navigation;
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
        await LeavePagesAsync();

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

    /// <summary>
    /// Sends the other tabs back to their first page. A list left open there, or items being picked for
    /// one, belong to the database just emptied, and would be saved to the one that takes its place.
    /// </summary>
    private async Task LeavePagesAsync()
    {
        await _navigation.ResetToAsync(ShellPage.Lists);
        await _navigation.ResetToAsync(ShellPage.Catalogs);
    }

    private void Clear()
    {
        _lists.Clear();
        _catalogs.Clear();
    }
}
