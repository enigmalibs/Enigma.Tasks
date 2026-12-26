using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;

namespace Enigma.Tasks.Android;

/// <summary>
/// The Android application object, which starts Avalonia with <see cref="AndroidApp"/>.
/// </summary>
/// <remarks>
/// <para>
/// Avalonia 12 starts the application here, once per process; <see cref="MainActivity"/> only hosts
/// the view the application's <c>MainViewFactory</c> builds. Named <c>MainApplication</c> rather than
/// the template's <c>Application</c>, which would shadow both <c>Android.App.Application</c> and
/// <c>Avalonia.Application</c>.
/// </para>
/// <para>
/// Every <c>using</c> sits above the namespace declaration on purpose: inside
/// <c>Enigma.Tasks.Android</c>, an inline <c>Android.…</c> name would resolve against this very
/// namespace. At file scope it resolves in the global namespace. The shared application class is
/// written <c>Mobile.App</c> in this project: <c>App</c> alone is the <c>Android.App</c> namespace.
/// </para>
/// </remarks>
[Application]
public class MainApplication : AvaloniaAndroidApplication<AndroidApp>
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="javaReference">The handle of the Java object this instance wraps.</param>
    /// <param name="transfer">How ownership of <paramref name="javaReference"/> is transferred.</param>
    /// <remarks>The constructor the Android runtime calls; never called from managed code.</remarks>
    protected MainApplication(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    /// <summary>
    /// Adds the Inter font the Enigma theme is designed around to Avalonia's set-up.
    /// </summary>
    /// <param name="builder">The builder Avalonia prepared for Android.</param>
    /// <returns>The builder.</returns>
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        return base.CustomizeAppBuilder(builder)
            .WithInterFont();
    }
}
