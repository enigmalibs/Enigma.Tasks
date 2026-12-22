using System.Linq;
using Avalonia.Controls;

namespace Enigma.Tasks.Mobile.Views.Pages;

/// <summary>
/// The one bit of a category's quick add a ViewModel cannot do, shared by the Checklist page and the
/// catalog editor.
/// </summary>
internal static class QuickAddFocus
{
    /// <summary>
    /// Puts the cursor back in the quick-add box next to the "+" that was tapped, so the next item can
    /// be typed at once. The "+" never takes the focus, but the box may have lost it before the tap.
    /// </summary>
    /// <param name="plus">The "+" button, which shares a panel with its box.</param>
    public static void Restore(object? plus)
    {
        if (plus is Control { Parent: Panel row } && row.Children.OfType<TextBox>().FirstOrDefault() is { } box)
        {
            box.Focus();
        }
    }
}
