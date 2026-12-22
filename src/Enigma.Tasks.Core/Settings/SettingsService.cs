using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Keeps the settings in a small JSON file.
/// </summary>
/// <remarks>
/// Written to a temporary file that then replaces the real one, so a
/// crash mid-write cannot leave the application without readable settings. A settings file that
/// cannot be read is not deleted either: the defaults are used, the caller is told, and the file
/// is only overwritten when something actually changes.
/// </remarks>
public sealed class SettingsService : ISettingsService
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly DataLocation _location;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="location">Where the settings file is.</param>
    public SettingsService(DataLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);

        _location = location;
    }

    /// <inheritdoc />
    public AppSettings Current { get; private set; } = new();

    /// <inheritdoc />
    public string SettingsPath => _location.SettingsPath;

    /// <inheritdoc />
    public event EventHandler<SettingsChangedEventArgs>? Changed;

    /// <inheritdoc />
    public async Task<string?> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_location.SettingsPath))
        {
            return null;
        }

        try
        {
            string json = await File.ReadAllTextAsync(_location.SettingsPath, cancellationToken)
                .ConfigureAwait(false);

            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, Options);

            if (settings is null)
            {
                return "The saved preferences are empty; the default values are used.";
            }

            Current = settings;

            return null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return "The saved preferences could not be read back (" + exception.Message +
                "); the default values are used.";
        }
    }

    /// <inheritdoc />
    public async Task UpdateAsync(
        Func<AppSettings, AppSettings> change,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(change);

        AppSettings updated;

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            updated = change(Current);

            if (updated == Current)
            {
                return;
            }

            Current = updated;

            await AtomicFile
                .WriteAsync(_location.SettingsPath, JsonSerializer.Serialize(updated, Options), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, new SettingsChangedEventArgs(updated));
    }
}
