using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The dialogs as the control library shows them, when whoever asked does not wait for the answer any more.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class DialogsTests(HeadlessAvaloniaFixture avalonia)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Cancelling_ClosesTheDialogAsDismissed(bool onItsThread)
    {
        avalonia.RunAsync(async () =>
        {
            ContentDialogService service = new();
            ContentDialog host = new();
            Window window = new() { Width = 600, Height = 400, Content = host };
            service.RegisterHost(host);
            window.Show();

            foreach (Func<CancellationToken, Task> ask in new Func<CancellationToken, Task>[]
            {
                async token => Assert.False(await Dialogs.ConfirmAsync(service, "Delete?", "It is gone after that.", "Delete", token)),
                async token => Assert.Null(await Dialogs.PromptAsync(service, "Name", "Trip", null, token)),
                async token => Assert.Null(await Dialogs.PromptTextAsync(service, "Paste", "A list.", "# Trip", "Import", token)),
            })
            {
                using CancellationTokenSource leaving = new();

                Task asked = ask(leaving.Token);
                Assert.False(asked.IsCompleted);
                Assert.True(host.IsOpen);

                if (onItsThread)
                {
                    leaving.Cancel();
                }
                else
                {
                    await leaving.CancelAsync();
                }

                await asked;
                Assert.False(host.IsOpen);

                // Too late to show it at all.
                await ask(leaving.Token);
                Assert.False(host.IsOpen);
            }

            window.Close();
        });
    }
}
