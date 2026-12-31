using System;
using System.Linq;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The lists of an application that starts where it was left: on the list that was open, or on all of them.
/// </summary>
public sealed class LastListService : ActiveListService
{
    private readonly ISettingsService _settings;
    private readonly BackgroundTasks _background;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="store">The stored lists.</param>
    /// <param name="scheduler">Writes a changed list shortly after it stops changing.</param>
    /// <param name="settings">Remembers which list was open.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public LastListService(
        IListReader store,
        SaveScheduler scheduler,
        ISettingsService settings,
        BackgroundTasks background)
        : base(store, scheduler, settings, background)
    {
        _settings = settings;
        _background = background;

        CurrentChanged += (_, _) =>
        {
            // Closed by whoever went back to all the lists: the next refresh must not open it again. Without a
            // list, it is the application that empties itself before it reads another database.
            if (Current is null && Entries.Count > 0)
            {
                Remember(null);
            }
        };
    }

    /// <inheritdoc />
    protected override WorkspaceEntry? ChooseNext()
    {
        string? wanted = _settings.Current.LastListId;

        // A list that has gone away since last time is not an error: all of them are shown.
        return Entries.FirstOrDefault(entry => string.Equals(entry.Id, wanted, StringComparison.Ordinal));
    }

    /// <inheritdoc />
    protected override void OnOpened(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Remember(entry.Id);
    }

    /// <summary>
    /// Writes down which list is open, for the next start.
    /// </summary>
    /// <param name="id">The list's identity, or <see langword="null"/> when all of them are shown.</param>
    /// <remarks>
    /// Not waited for: the page has changed either way, and the settings service writes one change at a time, in
    /// order. One that could not be remembered is logged, and not worth interrupting anyone over.
    /// </remarks>
    private void Remember(string? id)
        => _background.WatchQuietly(_settings.UpdateAsync(settings => settings with { LastListId = id }));
}
