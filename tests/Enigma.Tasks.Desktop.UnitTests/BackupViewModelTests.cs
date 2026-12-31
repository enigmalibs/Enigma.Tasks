using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Tasks.Core.Backup;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Enigma.Tasks.Desktop.ViewModels.Pages;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// The Database card's backup: everything to a file, and a file to the database in use.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class BackupViewModelTests
{
    private const string TwoAndOne = """
        {
          "format": "enigma-tasks-backup",
          "lists": [ { "name": "One", "categories": [] }, { "name": "Two", "categories": [] } ],
          "catalogs": [ { "name": "Holidays", "categories": [] } ]
        }
        """;

    private readonly HeadlessAvaloniaFixture _avalonia;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="avalonia">The shared headless platform.</param>
    public BackupViewModelTests(HeadlessAvaloniaFixture avalonia) => _avalonia = avalonia;

    [Fact]
    public void Exporting_WritesEverything_AnEditThatWasStillPendingIncluded()
    {
        Run(async context =>
        {
            context.App.Operations.AddCategory(context.App.Lists.Current!.List, "Habits");
            context.App.Lists.Touch();
            context.Picker.BackupDestination = Path.Combine(context.App.Root, "backup.json");

            await context.Backup.ExportCommand.ExecuteAsync(null);

            BackupContent file = BackupFile.Read(await File.ReadAllTextAsync(context.Picker.BackupDestination), context.App.Json);
            Assert.Equal("Habits", Assert.Single(Assert.Single(file.Lists).Categories).Name);
            Assert.Empty(file.Catalogs);
            AssertReported(context, InfoBarSeverity.Success, "1 list and 0 catalogs written to \"backup.json\".");
        });
    }

    [Fact]
    public void ADismissedDialog_DoesNothing()
    {
        Run(async context =>
        {
            await context.Backup.ExportCommand.ExecuteAsync(null);
            await context.Backup.ImportCommand.ExecuteAsync(null);

            Assert.Empty(context.InfoBar.Shown);
            Assert.True(context.Backup.IsNotBusy);
            Assert.Equal(["Here"], context.App.Lists.Entries.Select(entry => entry.List.Name));
        });
    }

    [Fact]
    public void Importing_AddsTheListsAndTheCatalogs()
    {
        Run(async context =>
        {
            context.Picker.BackupToOpen = context.App.WriteRaw("backup.json", TwoAndOne);

            await context.Backup.ImportCommand.ExecuteAsync(null);

            Assert.Equal(["Here", "One", "Two"], context.App.Lists.Entries.Select(entry => entry.List.Name));
            Assert.Equal(["Holidays"], context.App.Catalogs.Entries.Select(entry => entry.List.Name));
            Assert.Equal("Here", context.App.Lists.Current?.List.Name);
            AssertReported(context, InfoBarSeverity.Success, "2 lists and 1 catalog added.");
        });
    }

    [Fact]
    public void Importing_GoesToTheDatabaseInUse()
    {
        Run(async context =>
        {
            await context.App.Switcher.UseAsync(DatabaseKind.Remote);
            context.Picker.BackupToOpen = context.App.WriteRaw("backup.json", TwoAndOne);

            await context.Backup.ImportCommand.ExecuteAsync(null);

            Assert.Equal(2, (await context.App.Server.GetAllAsync(ListKind.List)).Count);
            Assert.Single(await context.App.Repository.GetAllAsync(ListKind.List));
        });
    }

    [Theory]
    [InlineData("""{ "name": "One", "categories": [] }""", "This file is one list, not a backup: import it from the lists page.")]
    [InlineData("hello", "This file is not JSON.")]
    public void AFileThatIsNotABackup_IsRefused_AndNothingMoves(string content, string expected)
    {
        Run(async context =>
        {
            object? open = context.App.Lists.Current;
            context.Picker.BackupToOpen = context.App.WriteRaw("file.json", content);

            await context.Backup.ImportCommand.ExecuteAsync(null);

            AssertReported(context, InfoBarSeverity.Error, expected);
            Assert.Same(open, context.App.Lists.Current);
            Assert.Single(await context.App.Repository.GetAllAsync(ListKind.List));
        });
    }

    [Fact]
    public void ADatabaseThatFailsPartWay_IsReported_AndWhatArrivedIsShown()
    {
        Run(async context =>
        {
            await context.App.Switcher.UseAsync(DatabaseKind.Remote);
            context.App.RemoteRepository.RefusedKind = ListKind.Catalog;
            context.Picker.BackupToOpen = context.App.WriteRaw("backup.json", TwoAndOne);

            await context.Backup.ImportCommand.ExecuteAsync(null);

            AssertReported(context, InfoBarSeverity.Error, "Nothing can be added.");
            Assert.Equal(["One", "Two"], context.App.Lists.Entries.Select(entry => entry.List.Name));
        });
    }

    [Fact]
    public void WhileOneRuns_NeitherCanBeStarted()
    {
        Run(async context =>
        {
            await context.App.Switcher.UseAsync(DatabaseKind.Remote);
            TaskCompletionSource answer = new();
            context.App.RemoteRepository.ReadGate = answer.Task;
            context.Picker.BackupDestination = Path.Combine(context.App.Root, "backup.json");

            Task running = context.Backup.ExportCommand.ExecuteAsync(null);
            Assert.False(context.Backup.ExportCommand.CanExecute(null));
            Assert.False(context.Backup.ImportCommand.CanExecute(null));

            answer.SetResult();
            await running;
            Assert.True(context.Backup.ExportCommand.CanExecute(null));
            Assert.True(context.Backup.ImportCommand.CanExecute(null));
        });
    }

    private static void AssertReported(BackupContext context, InfoBarSeverity severity, string message)
    {
        InfoBar shown = Assert.Single(context.InfoBar.Shown);
        Assert.Equal((message, severity), (shown.Message, shown.Severity));
    }

    private void Run(Func<BackupContext, Task> body)
        => _avalonia.RunAsync(async () =>
        {
            using BackupContext context = new();
            await context.App.Store.CreateAsync("Here");
            await context.App.Lists.ReloadAsync();
            context.App.Lists.Open(Assert.Single(context.App.Lists.Entries));
            await body(context);
        });

    private sealed class BackupContext : IDisposable
    {
        public BackupContext() => Backup = App.BuildBackup(Picker, InfoBar);

        public TempApp App { get; } = new(TimeSpan.FromMinutes(1));

        public ScriptedFilePicker Picker { get; } = new();

        public RecordingInfoBarService InfoBar { get; } = new();

        public BackupViewModel Backup { get; }

        public void Dispose() => App.Dispose();
    }
}
