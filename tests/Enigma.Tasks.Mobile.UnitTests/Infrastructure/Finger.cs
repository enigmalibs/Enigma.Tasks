using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// A finger on the screen, for the gestures a mouse does not make.
/// </summary>
/// <remarks>
/// It waits in a dispatcher frame, which is a real message loop: the pump of
/// <see cref="HeadlessAvaloniaFixture.RunAsync"/> runs what is posted, but fires no timer, and a long press is one.
/// </remarks>
internal sealed class Finger
{
    private readonly Window _window;
    private readonly IHeadlessTouchPointer _pointer;

    private Finger(Window window, Point at)
    {
        _window = window;
        _pointer = window.TouchBegin(at);
        At = at;
        Settle(window);
    }

    /// <summary>
    /// Gets where it is.
    /// </summary>
    public Point At { get; private set; }

    /// <summary>
    /// Puts a finger on the screen.
    /// </summary>
    /// <param name="window">The screen.</param>
    /// <param name="at">Where.</param>
    /// <returns>The finger.</returns>
    public static Finger Press(Window window, Point at) => new(window, at);

    /// <summary>
    /// Puts a finger in the middle of a control, and leaves it there for longer than a long press takes.
    /// </summary>
    /// <param name="window">The screen.</param>
    /// <param name="control">The control.</param>
    /// <returns>The finger.</returns>
    public static Finger Hold(Window window, Control control)
    {
        Finger finger = new(window, CentreOf(window, control));
        finger.Wait();

        return finger;
    }

    /// <summary>
    /// Finds the middle of a control.
    /// </summary>
    /// <param name="window">The screen.</param>
    /// <param name="control">The control.</param>
    /// <returns>The point, in the window.</returns>
    public static Point CentreOf(Window window, Control control)
        => control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window)!.Value;

    /// <summary>
    /// Lets layout, bindings and posted work finish.
    /// </summary>
    /// <param name="window">The screen.</param>
    public static void Settle(Window window)
    {
        window.UpdateLayout();
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    /// <summary>
    /// Leaves the finger where it is for longer than a long press takes.
    /// </summary>
    public void Wait()
    {
        TimeSpan hold = Assert.IsAssignableFrom<IPlatformSettings>(_window.GetPlatformSettings()).HoldWaitDuration;
        DispatcherFrame frame = new();
        DispatcherTimer.RunOnce(() => frame.Continue = false, hold + TimeSpan.FromMilliseconds(50));
        Dispatcher.UIThread.PushFrame(frame);
        Settle(_window);
    }

    /// <summary>
    /// Leaves the finger where it is until something happens.
    /// </summary>
    /// <param name="happened">Says whether it did.</param>
    public void WaitUntil(Func<bool> happened)
    {
        DateTime deadline = DateTime.UtcNow + TimeSpan.FromSeconds(3);
        DispatcherFrame frame = new();

        using (DispatcherTimer.Run(() => frame.Continue = !happened() && DateTime.UtcNow < deadline, TimeSpan.FromMilliseconds(10)))
        {
            Dispatcher.UIThread.PushFrame(frame);
        }

        Settle(_window);
        Assert.True(happened());
    }

    /// <summary>
    /// Moves the finger up or down, in steps a screen would report.
    /// </summary>
    /// <param name="y">Where to, in the window.</param>
    public void MoveTo(double y)
    {
        const int Steps = 6;
        double from = At.Y;

        for (int step = 1; step <= Steps; step++)
        {
            At = At.WithY(from + ((y - from) * step / Steps));
            _window.TouchMove(_pointer, At);
            Settle(_window);
        }
    }

    /// <summary>
    /// Takes the finger off the screen.
    /// </summary>
    public void Release()
    {
        _window.TouchEnd(_pointer, At);
        Settle(_window);
    }

    /// <summary>
    /// Takes the finger away from the application, as the system does for a gesture of its own.
    /// </summary>
    public void Cancel()
    {
        _pointer.Dispose();
        Settle(_window);
    }
}
