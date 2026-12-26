using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Navigation;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// An <see cref="IInfoBarService"/> that records what it was asked to show.
/// </summary>
/// <remarks>
/// The configuration callback is applied to a real <see cref="InfoBar"/>, so the test sees
/// exactly what the control would have been given. That needs the headless platform, which is
/// why the tests using it belong to the headless collection.
/// </remarks>
public sealed class RecordingInfoBarService : IInfoBarService
{
    private readonly List<InfoBar> _shown = [];
    private TaskCompletionSource _next = new();

    /// <summary>
    /// Gets everything that was shown, in order.
    /// </summary>
    public IReadOnlyList<InfoBar> Shown => _shown;

    /// <summary>
    /// Gets the last thing shown, if anything.
    /// </summary>
    public InfoBar? Last => _shown.Count == 0 ? null : _shown[^1];

    /// <summary>
    /// Gets or sets when the bar is closed, which is what the real service's task waits for. Never, unless a
    /// test says otherwise: a user may leave a bar open for as long as they like.
    /// </summary>
    public Task Closed { get; set; } = new TaskCompletionSource().Task;

    /// <inheritdoc />
    public void RegisterHost(InfoBar infoBar)
    {
    }

    /// <inheritdoc />
    public Task ShowAsync(Action<InfoBar>? configure = null)
    {
        InfoBar bar = new();
        configure?.Invoke(bar);
        _shown.Add(bar);

        TaskCompletionSource waited = _next;
        _next = new TaskCompletionSource();
        waited.SetResult();

        return Closed;
    }

    /// <summary>
    /// Waits for something to be shown that nobody waits for.
    /// </summary>
    /// <param name="count">How many bars there are by then, the ones shown before included.</param>
    /// <returns>The last of them.</returns>
    public async Task<InfoBar> WaitForAsync(int count)
    {
        while (_shown.Count < count)
        {
            await _next.Task.WaitAsync(TestContext.Current.CancellationToken);
        }

        return _shown[count - 1];
    }

    /// <inheritdoc />
    public Task HideAsync() => Task.CompletedTask;
}

/// <summary>
/// An <see cref="IShellNavigation"/> that only remembers where it was told to go.
/// </summary>
public sealed class RecordingShellNavigation : IShellNavigation
{
    private readonly List<ShellPage> _visited = [];

    /// <summary>
    /// Gets the pages it was sent to, in order.
    /// </summary>
    public IReadOnlyList<ShellPage> Visited => _visited;

    /// <summary>
    /// Gets a value indicating whether the shell was started.
    /// </summary>
    public bool Started { get; private set; }

    /// <inheritdoc />
    public INavigationService Service { get; } = new NavigationService();

    /// <inheritdoc />
    public ShellPage Current { get; private set; } = ShellPage.Checklist;

    /// <inheritdoc />
    public void Start(ShellPage page)
    {
        Started = true;
        GoTo(page);
    }

    /// <inheritdoc />
    public void GoTo(ShellPage page)
    {
        Current = page;
        _visited.Add(page);
    }

    /// <inheritdoc />
    public void ShowLanguage()
    {
    }
}
