using System;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// How everything in this application says something in the info bar.
/// </summary>
internal static class InfoBarServiceExtensions
{
    extension(IInfoBarService infoBar)
    {
        /// <summary>
        /// Shows a message in the info bar, and does not wait.
        /// </summary>
        /// <param name="title">The bar's title.</param>
        /// <param name="message">What happened.</param>
        /// <param name="severity">How serious it is.</param>
        /// <remarks>
        /// The task the service returns ends when the user closes the bar. A command that awaited it would
        /// stay busy until then, and what it had left to do would wait too.
        /// </remarks>
        public void Announce(string title, string message, InfoBarSeverity severity)
        {
            ArgumentNullException.ThrowIfNull(infoBar);

            _ = infoBar.ShowAsync(bar =>
            {
                bar.Title = title;
                bar.Message = message;
                bar.Severity = severity;
            });
        }
    }
}
