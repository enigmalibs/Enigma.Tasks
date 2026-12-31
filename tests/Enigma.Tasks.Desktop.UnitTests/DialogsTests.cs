using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Tests.Shared;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The dialogs as the control library shows them: where the keyboard goes, and what becomes of one when whoever asked
/// does not wait for the answer any more.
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
            (ContentDialogService service, ContentDialog host, Window window) = Show();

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

    [Fact]
    public void APrompt_IsReadyToTypeIn()
    {
        avalonia.RunAsync(async () =>
        {
            (ContentDialogService service, ContentDialog host, Window window) = Show();

            // Twice: the first dialog is also the first time that the host is laid out.
            for (int time = 0; time < 2; time++)
            {
                Task<string?> name = Dialogs.PromptAsync(service, "Name", "Trip", null, TestContext.Current.CancellationToken);
                TextBox box = Assert.IsType<TextBox>(host.Content);
                UiPump.Until(() => box.IsFocused);
                Assert.Equal("Trip", box.SelectedText);

                window.KeyTextInput("Rome");
                window.KeyPressQwerty(PhysicalKey.Tab, RawInputModifiers.None);
                window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
                Assert.Equal("Rome", await name);

                Task<string?> pasted = Dialogs.PromptTextAsync(
                    service, "Paste", "A list.", "# Trip", "Import", TestContext.Current.CancellationToken);
                UiPump.Until(() => host.IsOpen && window.FocusManager?.GetFocusedElement() is TextBox);

                window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
                Assert.Null(await pasted);
            }

            window.Close();
        });
    }

    [Fact]
    public void AConfirmation_GoesAheadOnlyWhenToldTo()
    {
        avalonia.RunAsync(async () =>
        {
            (ContentDialogService service, ContentDialog host, Window window) = Show();

            Task<bool> confirmed = Dialogs.ConfirmAsync(
                service, "Delete?", "It is gone after that.", "Delete", TestContext.Current.CancellationToken);
            UiPump.Until(() => host.IsKeyboardFocusWithin);

            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            Assert.False(await confirmed);

            window.Close();
        });
    }

    [Fact]
    public void CancellingADialogThatWaits_LeavesTheOpenOneAlone()
    {
        avalonia.RunAsync(async () =>
        {
            (ContentDialogService service, ContentDialog host, Window window) = Show();
            using CancellationTokenSource leaving = new();

            Task<bool> open = Dialogs.ConfirmAsync(
                service, "Delete?", "It is gone after that.", "Delete", TestContext.Current.CancellationToken);
            Task<string?> waiting = Dialogs.PromptAsync(service, "Name", "Trip", null, leaving.Token);
            Assert.False(waiting.IsCompleted);

            List<string?> titles = [];
            host.PropertyChanged += (_, change) =>
            {
                if (change.Property == ContentDialog.IsOpenProperty && host.IsOpen)
                {
                    titles.Add(host.Title);
                }
            };

            leaving.Cancel();
            Assert.True(host.IsOpen);
            Assert.False(open.IsCompleted);

            await service.HideAsync();
            Assert.False(await open);
            Assert.Null(await waiting);
            Assert.False(host.IsOpen);
            Assert.Empty(titles);

            // The next one has its turn as if nothing had been asked in between.
            Task<bool> next = Dialogs.ConfirmAsync(
                service, "Remove?", "It is gone after that.", "Remove", TestContext.Current.CancellationToken);
            UiPump.Until(() => host.IsOpen);
            Assert.Equal(["Remove?"], titles);
            await service.HideAsync();
            Assert.False(await next);

            window.Close();
        });
    }

    private static (ContentDialogService Service, ContentDialog Host, Window Window) Show()
    {
        ContentDialogService service = new();
        ContentDialog host = new();
        Window window = new() { Width = 600, Height = 400, Content = host };
        service.RegisterHost(host);
        window.Show();

        return (service, host, window);
    }
}
