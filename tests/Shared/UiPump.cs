using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading;
using Avalonia.Headless;
using Avalonia.Threading;
using Xunit;

namespace Enigma.Tasks.Tests.Shared;

/// <summary>
/// Runs the user interface from a test that is on its thread, until something has happened.
/// </summary>
/// <remarks>
/// It is for what only the dispatcher can tell: a page that has arrived, a report that was posted. Where there is
/// a task or an event to wait for, that is the better signal.
/// </remarks>
internal static class UiPump
{
    /// <summary>
    /// How long anything may take before it is taken for stuck: far longer than it needs, on a busy machine too.
    /// </summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Runs the dispatcher's jobs until a condition holds, or until the test is cancelled.
    /// </summary>
    /// <param name="condition">What to wait for.</param>
    /// <param name="what">The condition as it is written, for the message when it never holds.</param>
    /// <remarks>
    /// It ticks the render timer too: a page transition is an animation, and headless animation time only moves on
    /// a render tick.
    /// </remarks>
    public static void Until(Func<bool> condition, [CallerArgumentExpression(nameof(condition))] string? what = null)
    {
        ArgumentNullException.ThrowIfNull(condition);

        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        long started = Stopwatch.GetTimestamp();

        while (!condition())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Stopwatch.GetElapsedTime(started) > Limit)
            {
                throw new TimeoutException("It never came to this: " + what);
            }

            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            RunFor(TimeSpan.FromMilliseconds(1));
            Dispatcher.UIThread.RunJobs();
        }
    }

    /// <summary>
    /// Runs the dispatcher as the application does, its timers included, which running its jobs alone leaves out.
    /// </summary>
    /// <param name="duration">For how long.</param>
    public static void RunFor(TimeSpan duration)
    {
        DispatcherFrame frame = new();
        DispatcherTimer.RunOnce(() => frame.Continue = false, duration);
        Dispatcher.UIThread.PushFrame(frame);
    }
}
