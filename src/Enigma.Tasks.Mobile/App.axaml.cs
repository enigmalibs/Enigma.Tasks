using System;
using System.Globalization;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using Enigma.Tasks.Core.DependencyInjection;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Localization;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.DependencyInjection;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Mobile;

/// <summary>
/// The Avalonia <see cref="Application"/>, and the composition root.
/// </summary>
/// <remarks>
/// <para>
/// The generic host is built and <b>started</b>, never run: the platform's activity lifetime runs the
/// application, and the host only supplies services. It comes from
/// <see cref="Host.CreateEmptyApplicationBuilder"/>, because <c>Host.CreateApplicationBuilder</c>'s
/// defaults are desktop and server assumptions with no place on a phone — <c>appsettings.json</c>
/// files watched on the content root, and a console lifetime.
/// </para>
/// <para>
/// The host is never stopped either: Android ends an application by ending its process, with no
/// exit event to hang anything on. What must not be lost — a list ticked a moment ago — is flushed
/// when the application goes to the background instead.
/// </para>
/// </remarks>
public partial class App : Application
{
    private IHost? _host;
    private string? _settingsWarning;
    private CancellationTokenSource? _reading;

    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        switch (ApplicationLifetime)
        {
            // Android: the factory runs once per activity, and an activity can be re-created during a
            // session, so each call builds a fresh visual tree around the same singleton ViewModels.
            case IActivityApplicationLifetime activity:
            {
                IServiceProvider services = Start();
                activity.MainViewFactory = () => CreateShell(services);
                break;
            }

            // The single-view fallback, as Avalonia's own template keeps it — the shape iOS uses.
            case ISingleViewApplicationLifetime singleView:
            {
                IServiceProvider services = Start();
                singleView.MainView = CreateShell(services);
                break;
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Adds what only the platform has, after the application's own registrations so that its win.
    /// </summary>
    /// <param name="services">The collection to register into.</param>
    /// <remarks>
    /// Avalonia constructs this class itself, so there is no constructor to hand anything to: a platform's head
    /// starts a class of its own, derived from this one.
    /// </remarks>
    protected virtual void AddPlatformServices(IServiceCollection services)
    {
    }

    /// <summary>
    /// Builds the application host. Exposed so the tests can assert the container resolves
    /// everything the shell needs.
    /// </summary>
    /// <returns>The built, unstarted host.</returns>
    internal IHost BuildHost()
    {
        HostApplicationBuilder builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());

        ConfigureServices(builder.Services);
        AddPlatformServices(builder.Services);

        return builder.Build();
    }

    /// <summary>
    /// Registers everything the application needs.
    /// </summary>
    /// <param name="services">The collection to register into.</param>
    internal static void ConfigureServices(IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // A phone follows its own light and dark setting until told otherwise.
        services.AddTasksCore(AppPaths.Defaults(), new AppSettings { Theme = ThemePreference.System });
        services.AddTasksMobile();
    }

    /// <summary>
    /// Builds one activity's shell: the view, its ViewModel, and a fresh navigation stack.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="settingsWarning">What reading the settings reported, shown once the lists load.</param>
    /// <returns>The shell, ready to be hosted.</returns>
    internal static ShellView CreateShell(IServiceProvider services, string? settingsWarning = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        ShellViewModel viewModel = services.GetRequiredService<ShellViewModel>();
        ShellView shell = services.GetRequiredService<ShellView>();

        shell.DataContext = viewModel;
        INavigationService navigation = services.GetRequiredService<INavigationService>();
        shell.NavigationHost.Page = navigation.CreateRoot();

        // A page reads its texts when it is built, so another language takes new pages. Only a shell on
        // screen listens: the settings outlive an activity, and would keep its shell alive.
        ISettingsService settings = services.GetRequiredService<ISettingsService>();
        AppLanguage language = Localizer.Current;
        shell.AttachedToVisualTree += (_, _) => settings.Changed += OnSettingsChanged;
        shell.DetachedFromVisualTree += (_, _) => settings.Changed -= OnSettingsChanged;

        // The system file picker belongs to the activity's top level, which exists only once the
        // shell is on screen — and a re-created activity brings a new one.
        StorageFilePicker picker = services.GetRequiredService<StorageFilePicker>();
        shell.AttachedToVisualTree += (_, _) =>
        {
            if (TopLevel.GetTopLevel(shell) is { } topLevel)
            {
                picker.Attach(topLevel.StorageProvider);
            }
        };

        // Reading the database is I/O, so it starts once there is a shell to report a problem in. It is
        // a no-op for every shell after the first.
        services.GetRequiredService<BackgroundTasks>().Watch(viewModel.InitializeAsync(settingsWarning));

        return shell;

        // Raised on whichever thread wrote the file.
        void OnSettingsChanged(object? sender, SettingsChangedEventArgs e) => Dispatcher.UIThread.Post(() =>
        {
            if (e.Settings.Language != language)
            {
                language = e.Settings.Language;
                ApplyLanguage(services.GetRequiredService<LanguageSwitcher>(), language);
                shell.NavigationHost.Page = CreatePagesAgain(shell, navigation);
            }
        });
    }

    /// <summary>
    /// Puts the chosen language on everything built from now on. The caller is on the UI thread.
    /// </summary>
    /// <param name="switcher">Changes the language.</param>
    /// <param name="language">What the user chose.</param>
    internal static void ApplyLanguage(LanguageSwitcher switcher, AppLanguage language)
    {
        ArgumentNullException.ThrowIfNull(switcher);

        switcher.Use(language);

        if (Current is { } application)
        {
            // Fluent's own texts, which it reads from the resources.
            application.Resources["StringTextFlyoutCutText"] = Strings.CutText;
            application.Resources["StringTextFlyoutCopyText"] = Strings.CopyText;
            application.Resources["StringTextFlyoutPasteText"] = Strings.PasteText;
        }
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
    /// Paints the application in the preferred theme, now, whenever the preference changes, and —
    /// while the preference is System — whenever the phone switches between light and dark mode.
    /// </summary>
    /// <param name="settings">What the application remembers.</param>
    /// <remarks>
    /// <see cref="ISettingsService.Changed"/> is raised on whichever thread finished writing the file,
    /// and the theme may only be set on the UI thread, so the handlers marshal — with <c>Post</c>, so a
    /// UI thread blocked on a flush can never deadlock against them.
    /// </remarks>
    internal static void ObserveTheme(ISettingsService settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        ApplyTheme(settings.Current.Theme);
        settings.Changed += (_, e) => Dispatcher.UIThread.Post(() => ApplyTheme(e.Settings.Theme));

        if (Current?.PlatformSettings is { } platform)
        {
            platform.ColorValuesChanged += (_, _) => Dispatcher.UIThread.Post(() =>
            {
                if (settings.Current.Theme == ThemePreference.System)
                {
                    ApplyTheme(ThemePreference.System);
                }
            });
        }
    }

    /// <summary>
    /// Puts the chosen theme on the application. The caller is on the UI thread.
    /// </summary>
    /// <param name="preference">What the user chose.</param>
    /// <remarks>
    /// <para>
    /// System is <c>ThemeVariant.Default</c>, Avalonia's "follow the platform": that is what lets the
    /// application re-theme the moment the phone switches to dark mode, which Android reports to the
    /// activity rather than through an event this code could observe.
    /// </para>
    /// <para>
    /// The Enigma palette defines exactly a Light and a Dark dictionary, and a platform that cannot
    /// resolve Default leaves the application with no actual variant at all — every Enigma brush then
    /// resolves to nothing and the screen paints blank (the headless test platform does this after Dark
    /// → Default). Only then is the platform's variant requested explicitly instead.
    /// </para>
    /// </remarks>
    internal static void ApplyTheme(ThemePreference preference)
    {
        if (Current is not { } application)
        {
            return;
        }

        application.RequestedThemeVariant = preference switch
        {
            ThemePreference.Dark => ThemeVariant.Dark,
            ThemePreference.Light => ThemeVariant.Light,
            _ => ThemeVariant.Default,
        };

        if (preference == ThemePreference.System &&
            application.ActualThemeVariant != ThemeVariant.Light &&
            application.ActualThemeVariant != ThemeVariant.Dark)
        {
            application.RequestedThemeVariant = SystemVariant(application);
        }
    }

    /// <summary>
    /// Says which of the two variants the phone is in.
    /// </summary>
    /// <param name="application">The application whose platform is asked.</param>
    /// <returns>Dark when the platform says so, Light otherwise.</returns>
    internal static ThemeVariant SystemVariant(Application application)
    {
        ArgumentNullException.ThrowIfNull(application);

        return application.PlatformSettings?.GetColorValues().ThemeVariant == PlatformThemeVariant.Dark
            ? ThemeVariant.Dark
            : ThemeVariant.Light;
    }

    /// <summary>
    /// Builds the tabs again, with the same one shown: the one the language was changed on.
    /// </summary>
    private static ShellTabbedPage CreatePagesAgain(ShellView shell, INavigationService navigation)
    {
        ShellTab shown = (shell.NavigationHost.Page as ShellTabbedPage)?.SelectedTab ?? ShellTab.Lists;
        ShellTabbedPage pages = navigation.CreateRoot();
        pages.SelectedTab = shown;

        return pages;
    }

    private IServiceProvider Start()
    {
        IHost host = BuildHost();
        host.Start();
        _host = host;

        IServiceProvider services = host.Services;

        LastResort lastResort = services.GetRequiredService<LastResort>();
        lastResort.Subscribe();
        Dispatcher.UIThread.UnhandledException += CatchWith(lastResort);

        // Before the first view: the theme and the language are preferences, and a screen that paints dark
        // and then flips to light is a worse first impression than one that starts right.
        ISettingsService settings = services.GetRequiredService<ISettingsService>();
        _settingsWarning = settings.Load();
        ApplyLanguage(services.GetRequiredService<LanguageSwitcher>(), settings.Current.Language);
        ObserveTheme(settings);

        if (this.TryGetFeature<IActivatableLifetime>() is { } activatable)
        {
            activatable.Activated += OnActivated;
            activatable.Deactivated += OnDeactivated;
        }

        return services;
    }

    private ShellView CreateShell(IServiceProvider services)
    {
        string? warning = _settingsWarning;
        _settingsWarning = null;

        return CreateShell(services, warning);
    }

    /// <summary>
    /// Reads the lists again as the application comes back from the background, when they are in the
    /// remote database: somebody else may have changed them in the meantime.
    /// </summary>
    private async void OnActivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind != ActivationKind.Background || _host?.Services is not { } services)
        {
            return;
        }

        try
        {
            ShellViewModel shell = services.GetRequiredService<ShellViewModel>();
            shell.Resume();

            if (services.GetRequiredService<ISettingsService>().Current.Database == DatabaseKind.Remote)
            {
                using CancellationTokenSource reading = new();
                _reading = reading;
                await shell.RefreshAsync(reading.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Back in the background before the server answered: the lists are read again on the way out of it.
        }
        catch (Exception exception)
        {
            // An exception that leaves an async void handler ends the application, and what is on
            // screen is still there to work with.
            services.GetRequiredService<ILogger<App>>().LogFailure(exception, "Coming back from the background");
            services.GetRequiredService<INotificationService>().Show(
                string.Format(CultureInfo.CurrentCulture, Strings.LoadFailed, exception.Explanation));
        }
        finally
        {
            _reading = null;
        }
    }

    /// <summary>
    /// Stops reading, and writes whatever is pending as the application goes to the background, where Android may end
    /// the process without another word.
    /// </summary>
    private async void OnDeactivated(object? sender, ActivatedEventArgs e)
    {
        if (e.Kind == ActivationKind.Background && _host?.Services is { } services)
        {
            _reading?.Cancel();
            services.GetRequiredService<ShellViewModel>().Pause();

            if (services.GetService<Library>() is { } library)
            {
                await library.FinishAsync();
            }
        }
    }
}
