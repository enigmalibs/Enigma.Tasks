using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// The application as a platform's head starts it: a class of the head's own, with what the platform has.
/// </summary>
public sealed class HeadApp : App
{
    /// <summary>
    /// Gets the platform's protected storage.
    /// </summary>
    public RecordingSecretStore Secrets { get; } = new();

    /// <inheritdoc />
    protected override void AddPlatformServices(IServiceCollection services) => services.AddSingleton<ISecretStore>(Secrets);
}
