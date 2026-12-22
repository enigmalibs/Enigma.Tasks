using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// Fades whatever is currently being dragged, so the row or card that is moving reads as a
/// thing in flight rather than as a second copy of itself.
/// </summary>
public sealed class DragOpacity : IValueConverter
{
    /// <summary>
    /// The one instance the templates bind to.
    /// </summary>
    public static readonly DragOpacity Instance = new();

    private DragOpacity()
    {
    }

    /// <inheritdoc />
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? 0.45d : 1d;

    /// <inheritdoc />
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
