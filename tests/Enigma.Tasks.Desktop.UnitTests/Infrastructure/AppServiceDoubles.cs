using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.Services.Secrets;
using Enigma.Tasks.Core.Serialization;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// An <see cref="IFilePicker"/> that answers with whatever the test put in it.
/// </summary>
public sealed class ScriptedFilePicker : IFilePicker
{
    /// <summary>
    /// Gets or sets the path the open dialog returns; <see langword="null"/> means cancelled.
    /// </summary>
    public string? OpenPath { get; set; }

    /// <summary>
    /// Gets or sets the path the save dialog returns; <see langword="null"/> means cancelled.
    /// </summary>
    public string? SavePath { get; set; }

    /// <summary>
    /// Gets or sets where a backup goes; <see langword="null"/> means cancelled.
    /// </summary>
    public string? BackupDestination { get; set; }

    /// <summary>
    /// Gets or sets the backup to open; <see langword="null"/> means cancelled.
    /// </summary>
    public string? BackupToOpen { get; set; }

    /// <summary>
    /// Gets the file name the save dialog was offered.
    /// </summary>
    public string? SuggestedFileName { get; private set; }

    /// <summary>
    /// Gets the format the save dialog was asked for.
    /// </summary>
    public ListFormat? SuggestedFormat { get; private set; }

    /// <inheritdoc />
    public Task<string?> PickListToOpenAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(OpenPath);

    /// <inheritdoc />
    public Task<string?> PickDestinationAsync(
        string suggestedFileName,
        ListFormat format,
        CancellationToken cancellationToken = default)
    {
        SuggestedFileName = suggestedFileName;
        SuggestedFormat = format;

        return Task.FromResult(SavePath);
    }

    /// <inheritdoc />
    public Task<string?> PickBackupDestinationAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(BackupDestination);

    /// <inheritdoc />
    public Task<string?> PickBackupToOpenAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(BackupToOpen);
}

/// <summary>
/// An <see cref="ICommandRunner"/> that starts nothing and answers as the test says.
/// </summary>
public sealed class ScriptedCommandRunner : ICommandRunner
{
    private readonly List<(string FileName, IReadOnlyList<string> Arguments, string? StandardInput)> _ran = [];

    /// <summary>
    /// Gets or sets what the command does; by default it succeeds without a word.
    /// </summary>
    public Func<CancellationToken, Task<CommandResult>> Answer { get; set; }
        = _ => Task.FromResult(new CommandResult(0, "", ""));

    /// <summary>
    /// Gets the commands asked for, in order.
    /// </summary>
    public IReadOnlyList<(string FileName, IReadOnlyList<string> Arguments, string? StandardInput)> Ran => _ran;

    /// <inheritdoc />
    public Task<CommandResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string? standardInput,
        CancellationToken cancellationToken = default)
    {
        _ran.Add((fileName, arguments, standardInput));

        return Answer(cancellationToken);
    }
}

/// <summary>
/// An <see cref="IContentDialogService"/> that shows nothing and answers as the test says.
/// </summary>
/// <remarks>
/// The configuration callback is applied to a real <see cref="ContentDialog"/>, so
/// <see cref="Respond"/> sees exactly what the user would have seen — and can type into the box
/// the dialog put there, which is how the rename and paste tests work. That needs the headless
/// platform.
/// </remarks>
public sealed class ScriptedContentDialogService : IContentDialogService
{
    private readonly List<ContentDialog> _shown = [];

    /// <summary>
    /// Gets or sets what the user does. The default dismisses every dialog.
    /// </summary>
    public Func<ContentDialog, DialogResult> Respond { get; set; } = _ => DialogResult.None;

    /// <summary>
    /// Gets every dialog that was shown, in order.
    /// </summary>
    public IReadOnlyList<ContentDialog> Shown => _shown;

    /// <summary>
    /// Gets the last dialog shown, if any.
    /// </summary>
    public ContentDialog? Last => _shown.Count == 0 ? null : _shown[^1];

    /// <inheritdoc />
    public void RegisterHost(ContentDialog dialog)
    {
    }

    /// <inheritdoc />
    public Task<DialogResult> ShowAsync(Action<ContentDialog> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        ContentDialog dialog = new();
        configure(dialog);
        _shown.Add(dialog);

        return Task.FromResult(Respond(dialog));
    }

    /// <inheritdoc />
    public Task<DialogResult> ShowMessageAsync(string title, string message, string closeButtonText = "OK")
        => ShowAsync(dialog =>
        {
            dialog.Title = title;
            dialog.Content = message;
            dialog.CloseButtonText = closeButtonText;
        });

    /// <inheritdoc />
    public Task HideAsync() => Task.CompletedTask;
}

/// <summary>
/// Finds a control inside a dialog's content, whatever it was wrapped in.
/// </summary>
public static class DialogContent
{
    /// <summary>
    /// Finds the first control of a type inside a dialog.
    /// </summary>
    /// <typeparam name="T">What to look for.</typeparam>
    /// <param name="dialog">The dialog to look in.</param>
    /// <returns>The control, or <see langword="null"/> when there is none.</returns>
    public static T? Find<T>(ContentDialog? dialog)
        where T : Control
        => dialog?.Content switch
        {
            T found => found,
            Panel panel => FindIn<T>(panel),
            _ => null,
        };

    private static T? FindIn<T>(Panel panel)
        where T : Control
    {
        foreach (Control child in panel.Children)
        {
            if (child is T found)
            {
                return found;
            }

            if (child is Panel nested && FindIn<T>(nested) is { } deeper)
            {
                return deeper;
            }
        }

        return null;
    }
}
