using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.Input;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// An exception that nothing caught on the UI thread: in the log, said once, and the application goes on.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class LastResortTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void WhatTheUiThreadThrows_IsLoggedAndSaidOnce_AndTheApplicationGoesOn()
    {
        RecordingNotifications notifications = new();
        using TempApp app = new(services => services.AddSingleton<INotificationService>(notifications));

        fixture.RunAsync(async () =>
        {
            InvalidOperationException posted = new("Posted.");
            InvalidOperationException commanded = new("In a command.");
            DispatcherUnhandledExceptionEventHandler handler = App.CatchWith(app.Get<LastResort>());
            Dispatcher.UIThread.UnhandledException += handler;

            try
            {
                bool wentOn = false;
                Dispatcher.UIThread.Post(() => throw posted);
                new AsyncRelayCommand(async () =>
                {
                    await Task.Yield();

                    throw commanded;
                }).Execute(null);
                Dispatcher.UIThread.Post(() => wentOn = true, DispatcherPriority.Background);
                Dispatcher.UIThread.RunJobs();

                Assert.True(wentOn);
            }
            finally
            {
                Dispatcher.UIThread.UnhandledException -= handler;
            }

            Assert.Equal("Something went wrong. The last thing you did may not be complete.", await notifications.WaitForAsync(1));
            Dispatcher.UIThread.RunJobs();
            Assert.Single(notifications.Shown);

            // In no particular order: the dispatcher runs what an await resumes before what was posted.
            Assert.All(app.Log.Entries, entry => Assert.Equal(LogLevel.Critical, entry.Level), throwIfEmpty: true);
            Assert.Equivalent(new[] { posted.Message, commanded.Message }, app.Log.Entries.Select(entry => entry.Exception?.Message), strict: true);
        });
    }
}
