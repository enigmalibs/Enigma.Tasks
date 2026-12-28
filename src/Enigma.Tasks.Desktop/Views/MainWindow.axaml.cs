using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Platform.Storage;
using Enigma.Tasks.Desktop.ViewModels;

namespace Enigma.Tasks.Desktop.Views;

/// <summary>
/// The application's only window: the navigation rail, the current page, and the three overlay
/// hosts the Enigma services draw into.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <remarks>
    /// <c>InitializeComponent</c> rather than <c>AvaloniaXamlLoader.Load(this)</c>: the loader
    /// builds the tree but leaves every <c>x:Name</c> field null, so the three overlay hosts
    /// below would be handed to <c>RegisterHost</c> as nulls and the first dialog, overlay or
    /// notification of the session would fail. The generated method is what assigns them.
    /// </remarks>
    public MainWindow()
    {
        InitializeComponent();

        // Dropping a list on the window is the shortest path there is from "a file someone sent
        // me" to "a list I can tick off", which is the whole reason this application exists.
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private static IReadOnlyList<string> PathsOf(DragEventArgs e)
        => e.DataTransfer.TryGetFiles() is { } files
            ? [.. files.Select(file => file.TryGetLocalPath()).OfType<string>().Where(path => path.Length > 0)]
            : [];

    private static void OnDragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = PathsOf(e).Count > 0 ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private async void OnDrop(object? sender, DragEventArgs e)
    {
        IReadOnlyList<string> paths = PathsOf(e);
        e.Handled = true;

        if (paths.Count > 0 && DataContext is MainWindowViewModel viewModel)
        {
            await viewModel.ImportDroppedAsync(paths);
        }
    }
}
