using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The three dialogs this application asks for: confirm, type a name, paste a list.
/// </summary>
/// <remarks>
/// <para>
/// Built in code rather than as XAML views because each is a label and one control: a view, a
/// ViewModel and a registration each would be three files to say "type a name here".
/// </para>
/// <para>
/// Dismissing a dialog with Escape or by clicking the scrim yields <c>DialogResult.None</c>, not
/// <c>Close</c>, so every check here is against <c>Primary</c> and nothing else.
/// </para>
/// </remarks>
public static class Dialogs
{
    /// <summary>
    /// Asks a yes-or-no question.
    /// </summary>
    /// <param name="service">The dialog host.</param>
    /// <param name="title">The question.</param>
    /// <param name="message">What is at stake.</param>
    /// <param name="confirmText">The label of the button that goes ahead.</param>
    /// <param name="cancellationToken">Closes the dialog as dismissed.</param>
    /// <returns><see langword="true"/> only when that button was pressed.</returns>
    public static async Task<bool> ConfirmAsync(
        IContentDialogService service,
        string title,
        string message,
        string confirmText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);

        DialogResult result = await ShowAsync(service, dialog =>
        {
            dialog.Title = title;
            dialog.Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap };
            dialog.PrimaryButtonText = confirmText;
            dialog.CloseButtonText = Strings.Cancel;
            dialog.DefaultButton = DefaultButton.Close;
        }, cancellationToken);

        return result == DialogResult.Primary;
    }

    /// <summary>
    /// Asks for a line of text.
    /// </summary>
    /// <param name="service">The dialog host.</param>
    /// <param name="title">What is being asked for.</param>
    /// <param name="initial">What the box starts with.</param>
    /// <param name="confirmText">The label of the button that accepts.</param>
    /// <param name="cancellationToken">Closes the dialog as dismissed.</param>
    /// <returns>What was typed, or <see langword="null"/> when the dialog was dismissed.</returns>
    public static async Task<string?> PromptAsync(
        IContentDialogService service,
        string title,
        string? initial = null,
        string? confirmText = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);

        TextBox box = new()
        {
            Text = initial ?? string.Empty,
            AcceptsReturn = false,
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };

        DialogResult result = await ShowAsync(service, dialog =>
        {
            dialog.Title = title;
            dialog.Content = box;
            dialog.PrimaryButtonText = confirmText ?? Strings.Ok;
            dialog.CloseButtonText = Strings.Cancel;
            dialog.DefaultButton = DefaultButton.Primary;
            TypeInto(box, dialog);
        }, cancellationToken);

        return result == DialogResult.Primary ? box.Text : null;
    }

    /// <summary>
    /// Asks for a block of text — a whole list, pasted in.
    /// </summary>
    /// <param name="service">The dialog host.</param>
    /// <param name="title">What is being asked for.</param>
    /// <param name="hint">What the user is expected to paste.</param>
    /// <param name="placeholder">An example of it.</param>
    /// <param name="confirmText">The label of the button that accepts.</param>
    /// <param name="cancellationToken">Closes the dialog as dismissed.</param>
    /// <returns>What was pasted, or <see langword="null"/> when the dialog was dismissed.</returns>
    public static async Task<string?> PromptTextAsync(
        IContentDialogService service,
        string title,
        string hint,
        string placeholder,
        string confirmText,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(service);

        TextBox box = new()
        {
            AcceptsReturn = true,
            AcceptsTab = false,
            MinHeight = 180,
            PlaceholderText = placeholder,
            TextWrapping = TextWrapping.NoWrap,
        };

        StackPanel content = new()
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = hint, TextWrapping = TextWrapping.Wrap },
                box,
            },
        };

        DialogResult result = await ShowAsync(service, dialog =>
        {
            dialog.Title = title;
            dialog.Content = content;
            dialog.PrimaryButtonText = confirmText;
            dialog.CloseButtonText = Strings.Cancel;
            dialog.DefaultButton = DefaultButton.Primary;
            TypeInto(box, dialog);
        }, cancellationToken);

        return result == DialogResult.Primary ? box.Text : null;
    }

    /// <summary>
    /// Puts the cursor in the box of a dialog as it opens, its text selected, so that the first keystroke replaces it.
    /// </summary>
    /// <param name="box">The box.</param>
    /// <param name="dialog">The dialog it is in.</param>
    private static void TypeInto(TextBox box, ContentDialog dialog)
    {
        // The dialog would focus the button that accepts, and what is typed would go nowhere.
        dialog.FocusMainButton = false;

        box.Loaded += (_, _) =>
        {
            box.Focus();
            box.SelectAll();
        };
    }

    private static async Task<DialogResult> ShowAsync(
        IContentDialogService service,
        Action<ContentDialog> configure,
        CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return DialogResult.None;
        }

        bool shown = false;
        Task hidden = Task.CompletedTask;
        DialogResult result;

        // The service shows one dialog at a time, and hides the one on screen: that is another one until this one has
        // had its turn. On its own thread, whichever thread cancels.
        await using (cancellationToken.Register(
            () => hidden = shown ? service.HideAsync() : Task.CompletedTask,
            useSynchronizationContext: true))
        {
            try
            {
                result = await service.ShowAsync(dialog =>
                {
                    // Whoever asked left before its turn came: thrown from here, it does not open.
                    cancellationToken.ThrowIfCancellationRequested();

                    configure(dialog);
                    shown = true;
                });
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                result = DialogResult.None;
            }
        }

        await hidden;

        return result;
    }
}
