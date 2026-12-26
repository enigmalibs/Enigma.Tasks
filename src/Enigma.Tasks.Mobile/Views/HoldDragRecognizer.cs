using System;
using Avalonia;
using Avalonia.Input;
using Avalonia.Input.GestureRecognizers;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Enigma.Tasks.Mobile.Views;

/// <summary>
/// Tells a hold from a tap and from a scroll: a finger that stays where it was put, for as long as the phone
/// says a long press is, drags what is under it.
/// </summary>
/// <remarks>
/// <para>
/// Once the hold is over, the recognizer takes the pointer. The button under the finger then lets go without
/// a click, and the page does not scroll. Until then it only watches, so a tap and a scroll are what they
/// would be without it.
/// </para>
/// <para>
/// Avalonia's own <c>Holding</c> event is not used: it does not say which pointer it is about, and a finger
/// that trembles by four pixels cancels it.
/// </para>
/// </remarks>
internal sealed class HoldDragRecognizer : GestureRecognizer
{
    private readonly ReorderArea _area;
    private IPointer? _pointer;
    private Visual? _source;
    private Point _pressed;
    private Point _finger;
    private IDisposable? _holding;
    private bool _dragging;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="area">Shows the drag.</param>
    public HoldDragRecognizer(ReorderArea area)
    {
        ArgumentNullException.ThrowIfNull(area);
        _area = area;
    }

    private IPlatformSettings? Platform => _area.GetPlatformSettings();

    /// <inheritdoc />
    protected override void PointerPressed(PointerPressedEventArgs e)
    {
        // Another finger, while the first one drags.
        if (_dragging)
        {
            return;
        }

        Forget();

        if (e.Source is Visual source
            && e.GetCurrentPoint(_area).Properties.IsLeftButtonPressed
            && ReorderArea.IsOnGrip(source)
            && Platform is { } platform)
        {
            _pointer = e.Pointer;
            _source = source;
            _pressed = _finger = e.GetPosition(_area);
            _holding = DispatcherTimer.RunOnce(OnHeld, platform.HoldWaitDuration);
        }
    }

    /// <inheritdoc />
    protected override void PointerMoved(PointerEventArgs e)
    {
        if (e.Pointer != _pointer)
        {
            return;
        }

        _finger = e.GetPosition(_area);

        if (_dragging)
        {
            _area.Follow(_finger);
            e.Handled = true;
        }
        else if (HasLeftItsPlace(e.Pointer.Type))
        {
            Forget();
        }
    }

    /// <inheritdoc />
    protected override void PointerReleased(PointerReleasedEventArgs e)
    {
        if (e.Pointer == _pointer && Forget())
        {
            _area.Drop();
            e.Handled = true;
        }
    }

    /// <inheritdoc />
    /// <remarks>The page scrolls, or the system took the finger away: a call, the back gesture.</remarks>
    protected override void PointerCaptureLost(IPointer pointer)
    {
        if (pointer == _pointer && Forget())
        {
            _area.PutBack();
        }
    }

    private void OnHeld()
    {
        _holding = null;

        if (_pointer is { } pointer && _source is { } source && _area.Lift(source, _finger))
        {
            _dragging = true;
            Capture(pointer);
        }
    }

    /// <summary>
    /// Says whether the finger went further than one that stays in place does, which is where a page starts to
    /// scroll.
    /// </summary>
    private bool HasLeftItsPlace(PointerType type)
    {
        Vector moved = _finger - _pressed;

        // The size of a tap is a box around the finger.
        return Platform is not { } platform || moved.Length > platform.GetTapSize(type).Height / 2;
    }

    /// <summary>
    /// Ends the hold, or the drag.
    /// </summary>
    /// <returns><see langword="true"/> when something was being dragged.</returns>
    private bool Forget()
    {
        bool dragging = _dragging;

        _holding?.Dispose();
        _holding = null;
        _pointer = null;
        _source = null;
        _dragging = false;

        return dragging;
    }
}
