using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Platform;
using Avalonia.Threading;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.ViewModels;

namespace Enigma.Tasks.Mobile.Views;

/// <summary>
/// The root of every activity: the tabs and their pages, the snackbar and the dialog overlay.
/// </summary>
public partial class ShellView : UserControl
{
    private IInsetsManager? _insets;
    private IInputPane? _keyboard;
    private DialogService? _dialog;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ShellView() => InitializeComponent();

    /// <summary>
    /// Gets the control the tabs and their pages are hosted in.
    /// </summary>
    public PageNavigationHost NavigationHost => Host;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        TopLevel? topLevel = TopLevel.GetTopLevel(this);
        _insets = topLevel?.InsetsManager;
        _keyboard = topLevel?.InputPane;

        if (_insets is not null)
        {
            // Edge to edge, as Android 15 expects of an application targeting it: the navigation bar
            // paints behind the status bar and makes room for it itself. Left to the default, the
            // system reserves the strip *and* the bar adds the inset again — a bar twice as tall.
            _insets.DisplayEdgeToEdgePreference = true;
            _insets.SafeAreaChanged += OnSafeAreaChanged;
        }

        if (_keyboard is not null)
        {
            _keyboard.StateChanged += OnKeyboardStateChanged;
        }

        ReadInsets();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_insets is not null)
        {
            _insets.SafeAreaChanged -= OnSafeAreaChanged;
            _insets = null;
        }

        if (_keyboard is not null)
        {
            _keyboard.StateChanged -= OnKeyboardStateChanged;
            _keyboard = null;
        }

        base.OnDetachedFromVisualTree(e);
    }

    /// <inheritdoc />
    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);

        ReadInsets();
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(System.EventArgs e)
    {
        if (_dialog is not null)
        {
            _dialog.PropertyChanged -= OnDialogPropertyChanged;
        }

        _dialog = (DataContext as ShellViewModel)?.Dialog;

        if (_dialog is not null)
        {
            _dialog.PropertyChanged += OnDialogPropertyChanged;
        }

        base.OnDataContextChanged(e);
    }

    /// <summary>
    /// Moves what is drawn over the pages, and the pages, out of the way of the system's strips and of the
    /// keyboard.
    /// </summary>
    /// <param name="insets">Where they are.</param>
    internal void ApplyInsets(KeyboardInsets insets)
    {
        // The scrim keeps the whole window, whatever is slid over it.
        DialogScrim.Padding = insets.Overlay;
        SnackbarLayer.Margin = insets.Overlay;
        (NavigationHost.Page as ShellTabbedPage)?.MakeRoomFor(insets);

        if (insets.Covered > 0)
        {
            // Once the layout has given the box its new place.
            Dispatcher.UIThread.Post(
                () => (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as TextBox)?.BringIntoView(),
                DispatcherPriority.Loaded);
        }
    }

    private void ReadInsets()
    {
        if (_insets is not null)
        {
            ApplyInsets(KeyboardInsets.From(_insets.SafeAreaPadding, Bounds.Height, _keyboard?.OccludedRect ?? default));
        }
    }

    // A keyboard that changes height without sliding only shows here: Android sends all the insets again.
    private void OnSafeAreaChanged(object? sender, SafeAreaChangedArgs e) => ReadInsets();

    private void OnKeyboardStateChanged(object? sender, InputPaneStateEventArgs e) => ReadInsets();

    /// <summary>
    /// Puts the cursor in a prompt's box as it opens, text selected, so the keyboard comes up and the
    /// first keystroke replaces the old name — the one bit of focus handling a ViewModel cannot do.
    /// </summary>
    private void OnDialogPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DialogService.IsOpen) && _dialog is { IsOpen: true, IsPrompt: true })
        {
            Dispatcher.UIThread.Post(() =>
            {
                PromptInput.Focus();
                PromptInput.SelectAll();
            });
        }
    }
}
