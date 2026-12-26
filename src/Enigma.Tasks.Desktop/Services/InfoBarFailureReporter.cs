using System;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Desktop.Resources;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Default <see cref="IFailureReporter"/>: the info bar.
/// </summary>
public sealed class InfoBarFailureReporter : IFailureReporter
{
    private readonly IInfoBarService _infoBar;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="infoBar">Shows the message.</param>
    public InfoBarFailureReporter(IInfoBarService infoBar)
    {
        ArgumentNullException.ThrowIfNull(infoBar);

        _infoBar = infoBar;
    }

    /// <inheritdoc />
    public void Report(string message)
        => Dispatcher.UIThread.Post(() => _infoBar.Announce(Strings.FailureTitle, message, InfoBarSeverity.Error));
}
