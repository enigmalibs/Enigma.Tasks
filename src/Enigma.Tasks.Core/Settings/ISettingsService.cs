using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Reads and writes what the application remembers between runs.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Gets the settings as they are now. Never <see langword="null"/>: before
    /// <see cref="Load"/> runs, this is the defaults.
    /// </summary>
    AppSettings Current { get; }

    /// <summary>
    /// Gets the file the settings are kept in.
    /// </summary>
    string SettingsPath { get; }

    /// <summary>
    /// Raised after <see cref="UpdateAsync"/> has changed something, whether or not the file could be written.
    /// </summary>
    /// <remarks>
    /// <strong>Raised on whichever thread finished writing the file</strong> — a thread-pool
    /// thread, in practice, not the one that asked for the change. A subscriber that touches a
    /// user interface must marshal onto its own thread before doing anything.
    /// </remarks>
    event EventHandler<SettingsChangedEventArgs>? Changed;

    /// <summary>
    /// Reads the settings file.
    /// </summary>
    /// <remarks>
    /// Not asynchronous, on purpose: it is a few hundred bytes, read once, before there is a window to keep
    /// responsive. The start of an application cannot await, and has nothing asynchronous to block on.
    /// </remarks>
    /// <returns>
    /// <see langword="null"/> when all went well, or a message to show when the file was there
    /// but unreadable and the defaults were used instead.
    /// </returns>
    string? Load();

    /// <summary>
    /// Changes the settings and writes them out.
    /// </summary>
    /// <param name="change">Produces the new settings from the current ones.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the file has been written.</returns>
    /// <exception cref="SettingsNotSavedException">
    /// The file could not be written. The settings have changed all the same, until the application is closed.
    /// </exception>
    Task UpdateAsync(Func<AppSettings, AppSettings> change, CancellationToken cancellationToken = default);
}
