using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.Tasks.Android;

/// <summary>
/// The shared application with what only Android has: its protected storage and its log.
/// </summary>
public sealed class AndroidApp : Mobile.App
{
    /// <inheritdoc />
    protected override void AddPlatformServices(IServiceCollection services)
    {
        services.AddSingleton<ILoggerProvider, LogcatLoggerProvider>();
        services.AddSingleton<ISecretStore>(provider => new FileSecretStore(
            provider.GetRequiredService<DataLocation>().SecretsPath,
            new AndroidKeystoreProtector()));
    }
}
