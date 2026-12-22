using System;
using System.Diagnostics;
using System.IO;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="ISystemInterop"/>, over the platform's own file manager.
/// </summary>
/// <remarks>
/// "Show me where my lists are" is the one thing this application cannot do inside its own
/// window, and it is worth doing well: a workspace the user cannot find is a workspace they
/// cannot back up, sync or attach to a message.
/// </remarks>
public sealed class SystemInterop : ISystemInterop
{
    private readonly ILogger<SystemInterop> _logger;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="logger">Receives the reason a folder could not be opened.</param>
    public SystemInterop(ILogger<SystemInterop> logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        _logger = logger;
    }

    /// <inheritdoc />
    public bool OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            Directory.CreateDirectory(path);

            // UseShellExecute is what makes a path open in the file manager rather than being
            // treated as an executable; on Linux the shell handler is xdg-open.
            ProcessStartInfo start = OperatingSystem.IsLinux()
                ? new ProcessStartInfo("xdg-open", [path])
                : new ProcessStartInfo(path) { UseShellExecute = true };

            using Process? process = Process.Start(start);

            return process is not null || !OperatingSystem.IsLinux();
        }
        catch (Exception exception) when (exception is SystemException or InvalidOperationException)
        {
            _logger.LogWarning(exception, "The folder {Path} could not be opened", path);

            return false;
        }
    }
}
