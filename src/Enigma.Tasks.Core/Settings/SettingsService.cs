using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    private readonly DataLocation _location;
    private readonly AppSettings _defaults;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="location">Where the settings file is.</param>
    /// <param name="defaults">What applies until the user says otherwise, if this application differs.</param>
    public SettingsService(DataLocation location, AppSettings? defaults = null)
    {
        ArgumentNullException.ThrowIfNull(location);

        _location = location;
        _defaults = defaults ?? new AppSettings();
        Current = _defaults;
    }

    /// <inheritdoc />
    public AppSettings Current { get; private set; }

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

            if (JsonNode.Parse(json) is not JsonObject file)
            {
                return "The saved preferences are empty; the default values are used.";
            }

            Current = Read(file);

            return null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return "The saved preferences could not be read back (" + exception.Message +
                "); the default values are used.";
        }
    }

    /// <summary>
    /// Reads the settings a file holds, over the defaults.
    /// </summary>
    /// <param name="file">The file's content.</param>
    /// <returns>Settings with every member set.</returns>
    /// <remarks>
    /// The source-generated serializer assigns every <c>init</c> property, so one the file does not
    /// mention would arrive as its type's default rather than as this application's.
    /// </remarks>
    private AppSettings Read(JsonObject file)
    {
        JsonObject merged = JsonSerializer.SerializeToNode(_defaults, SettingsJsonContext.Default.AppSettings)!.AsObject();

        foreach ((string name, JsonNode? value) in file)
        {
            if (value is not null)
            {
                merged[name] = value.DeepClone();
            }
        }

        return merged.Deserialize(SettingsJsonContext.Default.AppSettings)!;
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
                .WriteAsync(_location.SettingsPath, JsonSerializer.Serialize(updated, SettingsJsonContext.Default.AppSettings), cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }

        Changed?.Invoke(this, new SettingsChangedEventArgs(updated));
    }
}
