using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Styling;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Tasks.Core.DependencyInjection;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Desktop.DependencyInjection;
using Enigma.Tasks.Desktop.Resources;
using Enigma.Tasks.Desktop.Services;
using Enigma.Tasks.Desktop.ViewModels;
using Enigma.Tasks.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Desktop;

/// <summary>
/// The Avalonia <see cref="Application"/> for Enigma.Tasks, and the composition root.
/// </summary>
/// <remarks>
/// <para>
/// The host is <em>started</em>, never run: Avalonia's classic desktop lifetime runs the
/// application, and the host only supplies configuration, logging and services.
/// </para>
/// <para>
/// Every <c>using</c> directive in this project sits at file scope, above the namespace
/// declaration, and no type is ever written as an inline <c>Avalonia.Xxx</c> reference: inside a
/// namespace starting with <c>Enigma.</c>, <c>Avalonia</c> would bind to the
/// <c>Enigma.Avalonia</c> namespace shipped by Enigma.Avalonia.Desktop.
/// </para>
/// </remarks>
public partial class App : Application
{
    private IHost? _host;

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            IHost host = BuildHost();
            host.Start();
            _host = host;

            IServiceProvider services = host.Services;

            LastResort lastResort = services.GetRequiredService<LastResort>();
            lastResort.Subscribe();
            Dispatcher.UIThread.UnhandledException += CatchWith(lastResort);

            // Before the window: the theme and the language are preferences, and a window that paints
            // dark and then flips to light is a worse first impression than one that starts right.
            ISettingsService settings = services.GetRequiredService<ISettingsService>();
            settings.LoadAsync().GetAwaiter().GetResult();
            LanguageSwitcher switcher = services.GetRequiredService<LanguageSwitcher>();
            ApplyLanguage(switcher, settings.Current.Language);
            ObserveTheme(settings);

            MainWindow window = services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            ObserveLanguage(settings, switcher, viewModel);

            RegisterHosts(services, window);

            // Reading the workspace is I/O, so it happens once the window is on screen and has
            // somewhere to report a problem — not while the container is still resolving.
            window.Opened += OnMainWindowOpened;

            desktop.MainWindow = window;
            desktop.Exit += OnExit;
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Says what to do with an exception that nothing caught on the UI thread: log it, say so, and go on.
    /// </summary>
    /// <param name="lastResort">Logs it and tells the user.</param>
    /// <returns>The handler, for the dispatcher.</returns>
    /// <remarks>
    /// Going on is the lesser evil. What is on screen is still there, and what was changed is saved from memory a
    /// moment later: an application that closed instead would lose it.
    /// </remarks>
    internal static DispatcherUnhandledExceptionEventHandler CatchWith(LastResort lastResort)
    {
        ArgumentNullException.ThrowIfNull(lastResort);

        return (_, e) =>
        {
            lastResort.Handle(e.Exception);
            e.Handled = true;
        };
    }

    /// <summary>
    /// Paints the application in the preferred theme, now and whenever the preference changes.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <remarks>
    /// <para>
    /// <see cref="ISettingsService.Changed"/> is raised wherever the settings file finished being
    /// written — a thread-pool thread, in practice — and the theme is an
    /// <see cref="AvaloniaObject"/> property, which may only be written from the UI thread. The
    /// handler therefore marshals; before this did so, every settings change threw
    /// "The calling thread cannot access this object because a different thread owns it" inside
    /// whatever had asked for the change, which is how opening a list file came to report an
    /// import failure.
    /// </para>
    /// <para>
    /// <see cref="Dispatcher.Post(Action)"/> rather than <c>Invoke</c>: the exit path blocks the
    /// UI thread while it flushes, and a blocking marshal from a pool thread would deadlock
    /// against it. A theme that arrives one dispatcher turn later is not something anyone can
    /// see.
    /// </para>
    /// </remarks>
    internal static void ObserveTheme(ISettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ApplyTheme(settings.Current.Theme);
        settings.Changed += (_, e) => Dispatcher.UIThread.Post(() => ApplyTheme(e.Settings.Theme));
    }

    /// <summary>
    /// Puts the chosen theme on the application. The caller is on the UI thread.
    /// </summary>
    /// <param name="preference">What the user chose.</param>
    /// <remarks>
    /// <c>ThemeVariant.Default</c> is Avalonia's "follow the operating system", which is what
    /// the preference calls System.
    /// </remarks>
    internal static void ApplyTheme(ThemePreference preference)
    {
        if (Current is not { } application)
        {
            return;
        }

        application.RequestedThemeVariant = preference switch
        {
            // Written unqualified on purpose: inside a namespace beginning Enigma., an inline
            // Avalonia.Styling reference binds to Enigma.Avalonia and does not compile.
            ThemePreference.Dark => ThemeVariant.Dark,
            ThemePreference.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };
    }

    /// <summary>
    /// Changes the language of everything on screen whenever the preference changes.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <param name="switcher">Changes the language.</param>
    /// <param name="viewModel">What is on screen.</param>
    /// <remarks>Marshals to the UI thread for the reasons given at <see cref="ObserveTheme"/>.</remarks>
    internal static void ObserveLanguage(ISettingsService settings, LanguageSwitcher switcher, MainWindowViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(switcher);
        ArgumentNullException.ThrowIfNull(viewModel);

        settings.Changed += (_, e) => Dispatcher.UIThread.Post(() =>
        {
            if (ApplyLanguage(switcher, e.Settings.Language))
            {
                viewModel.ShowLanguage();
            }
        });
    }

    /// <summary>
    /// Puts the chosen language on everything built from now on. The caller is on the UI thread.
    /// </summary>
    /// <param name="switcher">Changes the language.</param>
    /// <param name="language">What the user chose.</param>
    /// <returns><see langword="true"/> when it was another one until now.</returns>
    internal static bool ApplyLanguage(LanguageSwitcher switcher, AppLanguage language)
    {
        ArgumentNullException.ThrowIfNull(switcher);

        bool changed = switcher.Use(language);

        if (Current is not { } application)
        {
            return changed;
        }

        foreach ((string key, string french) in ThemeTexts.French)
        {
            if (language == AppLanguage.French)
            {
                application.Resources[key] = french;
            }
            else
            {
                application.Resources.Remove(key);
            }
        }

        return changed;
    }

    /// <summary>
    /// Builds the application host. Exposed so the tests can assert the container resolves
    /// everything the shell needs without starting a window.
    /// </summary>
    /// <returns>The built, unstarted host.</returns>
    internal static IHost BuildHost()
    {
        // A desktop application must not depend on its working directory, so configuration is
        // read from beside the executable.
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Logging.SetMinimumLevel(LogLevel.Information);

        ConfigureServices(builder.Services);

        return builder.Build();
    }

    /// <summary>
    /// Registers everything the application needs. Kept separate from <see cref="BuildHost"/> so
    /// a test can validate the whole container without an Avalonia platform behind it.
    /// </summary>
    /// <param name="services">The collection to register into.</param>
    internal static void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddEnigmaDesktopServices();
        services.AddTasksCore(AppPaths.Defaults());
        services.AddTasksApp();
    }

    /// <summary>
    /// Hands the window's overlay hosts and storage provider to the services that need them. All
    /// five run before the window is shown: a service whose host is still unregistered throws
    /// the moment a page asks it for a dialog, an overlay or a picker.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="window">The main window.</param>
    internal static void RegisterHosts(IServiceProvider services, MainWindow window)
    {
        services.GetRequiredService<IContentDialogService>().RegisterHost(window.HostDialog);
        services.GetRequiredService<IOverlayService>().RegisterHost(window.HostOverlay);
        services.GetRequiredService<IInfoBarService>().RegisterHost(window.HostInfoBar);
        services.GetRequiredService<IFileDialogService>().SetStorageProvider(window.StorageProvider);
        services.GetRequiredService<IFolderDialogService>().SetStorageProvider(window.StorageProvider);
    }

    private async void OnMainWindowOpened(object? sender, EventArgs e)
    {
        if (sender is MainWindow { DataContext: MainWindowViewModel viewModel } window)
        {
            window.Opened -= OnMainWindowOpened;

            await viewModel.InitializeAsync();
        }
    }

    private void OnExit(object? sender, ControlledApplicationLifetimeExitEventArgs e)
    {
        IHost? host = _host;

        if (host is null)
        {
            return;
        }

        _host = null;
        Shutdown(host);
    }

    /// <summary>
    /// Writes what is still waiting, then ends the host. Returns once both are done.
    /// </summary>
    /// <param name="host">The host the application ran on.</param>
    /// <remarks>
    /// Blocking is right here, and only here: the process is tearing down, and a change that is never written
    /// is exactly what must not happen on the way out. It is also safe only because the work runs on the
    /// thread pool: this is the user interface's thread, and anything that had to come back to it would wait
    /// for ever.
    /// </remarks>
    internal static void Shutdown(IHost host)
    {
        ArgumentNullException.ThrowIfNull(host);

        using (host)
        {
            Task.Run(async () =>
            {
                if (host.Services.GetService<Library>() is { } library)
                {
                    await library.FlushAsync();
                }

                await host.StopAsync();
            }).GetAwaiter().GetResult();
        }
    }
}
