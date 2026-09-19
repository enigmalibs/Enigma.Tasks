using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Keeps the settings in a small JSON file beside the lists.
/// </summary>
/// <remarks>
/// Written the same way a list is — to a temporary file that then replaces the real one — so a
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

    private readonly SettingsLocation _location;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="location">Where the settings file is, and the default workspace folder.</param>
    public SettingsService(SettingsLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);

        _location = location;
        Current = new AppSettings { WorkspacePath = location.DefaultWorkspacePath };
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

            AppSettings? settings = JsonSerializer.Deserialize<AppSettings>(json, Options);

            if (settings is null)
            {
                return "Les préférences enregistrées sont vides ; les valeurs par défaut sont utilisées.";
            }

            Current = string.IsNullOrWhiteSpace(settings.WorkspacePath)
                ? settings with { WorkspacePath = _location.DefaultWorkspacePath }
                : settings;

            return null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            return "Les préférences enregistrées n’ont pas pu être relues (" + exception.Message +
                ") ; les valeurs par défaut sont utilisées.";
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
