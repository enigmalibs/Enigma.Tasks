using System;
using System.Linq;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The lists of an application that always shows one: the one that was open last time, or the first.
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
        IWorkspaceStore store,
        SaveScheduler scheduler,
        ISettingsService settings,
        BackgroundTasks background)
        : base(store, scheduler, settings, background)
    {
        _settings = settings;
        _background = background;
    }

    /// <inheritdoc />
    protected override WorkspaceEntry? ChooseNext()
    {
        string? wanted = _settings.Current.LastListId;

        // A list that has gone away since last time is not an error: fall back to the first one,
        // which is what a user who opens the application expects to see anyway.
        return Entries.FirstOrDefault(entry => string.Equals(entry.Id, wanted, StringComparison.Ordinal))
            ?? Entries.FirstOrDefault();
    }

    /// <inheritdoc />
    protected override void OnOpened(WorkspaceEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        // Not waited for: the list is open either way, and the settings service writes one change at a time,
        // in order. One that could not be remembered is logged, and not worth interrupting anyone over.
        _background.WatchQuietly(_settings.UpdateAsync(settings => settings with { LastListId = entry.Id }));
    }
}
