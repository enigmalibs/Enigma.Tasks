using System;
using Avalonia;

namespace Enigma.Tasks.Mobile.Views;

/// <summary>
/// How much room the on-screen keyboard takes from what is drawn above it.
/// </summary>
/// <remarks>
/// The application draws edge to edge, so Android does not resize its window for the keyboard, and does not
/// count the keyboard in the safe area either.
/// </remarks>
/// <param name="SafeArea">The strips the system draws over the window: status bar, gesture bar, cutout.</param>
/// <param name="Covered">The height the keyboard covers, from the bottom of the window; 0 when closed.</param>
public readonly record struct KeyboardInsets(Thickness SafeArea, double Covered)
{
    /// <summary>
    /// Reads where the keyboard is.
    /// </summary>
    /// <param name="safeArea">The strips the system draws over the window.</param>
    /// <param name="windowHeight">The height of the window.</param>
    /// <param name="keyboard">The part of the window the keyboard covers, empty when it is closed.</param>
    /// <returns>The insets.</returns>
    public static KeyboardInsets From(Thickness safeArea, double windowHeight, Rect keyboard)
        => new(safeArea, keyboard.Height > 0 ? Math.Max(0, windowHeight - keyboard.Top) : 0);

    /// <summary>
    /// Gets what keeps a dialog, or a message, clear of the system's strips and of the keyboard.
    /// </summary>
    public Thickness Overlay => new(SafeArea.Left, SafeArea.Top, SafeArea.Right, Math.Max(SafeArea.Bottom, Covered));

    /// <summary>
    /// Gets the height the pages give up. The bar below them stays where it is, behind the keyboard: above
    /// it, it would take the room the text needs.
    /// </summary>
    /// <param name="barHeight">The height of the bar, without the strip the system draws below it.</param>
    /// <returns>The height, from the bottom of the pages.</returns>
    public double PagesBelow(double barHeight) => Math.Max(0, Covered - SafeArea.Bottom - barHeight);
}
