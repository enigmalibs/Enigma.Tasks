using System;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Says what an edit did in the InfoBar, where a deletion names the shortcut that undoes it.
/// </summary>
public sealed class InfoBarEditorMessages : IEditorMessages
{
    private readonly IInfoBarService _infoBar;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="infoBar">Where it is said.</param>
    public InfoBarEditorMessages(IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(infoBar);

        _infoBar = infoBar;
    }

    /// <inheritdoc />
    public void ShowDeleted(ListRemoval removal, Action undo)
    {
        ArgumentNullException.ThrowIfNull(removal);

        _infoBar.Announce(
            Strings.DeletedTitle,
            removal is CategoryRemoval ? Messages.CategoryDeleted(removal.Label) : Messages.ItemDeleted(removal.Label),
            InfoBarSeverity.Info);
    }

    /// <inheritdoc />
    public void ShowRestored(ListRemoval removal)
    {
        ArgumentNullException.ThrowIfNull(removal);

        _infoBar.Announce(Strings.DoneTitle, Messages.Restored(removal.Label), InfoBarSeverity.Success);
    }

    /// <inheritdoc />
    public void ShowAdded(int added, string listName)
    {
        // The page the user comes back to shows that nothing changed; a bar to close would add nothing.
        if (added > 0)
        {
            _infoBar.Announce(Strings.ItemsAddedTitle, Messages.ItemsAdded(added, listName), InfoBarSeverity.Success);
        }
    }
}
