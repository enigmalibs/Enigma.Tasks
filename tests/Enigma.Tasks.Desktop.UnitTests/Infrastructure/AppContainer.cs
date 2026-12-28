using System;
using System.IO;
using Enigma.Tasks.Core.Settings;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The application's container as it is in production, for a test that only resolves and draws.
/// </summary>
public static class AppContainer
{
    /// <summary>
    /// Builds the container. The only thing it does not share with the application is where the data is: a
    /// folder that does not exist, so that neither a mistake nor the log can reach the user's own.
    /// </summary>
    /// <returns>The container.</returns>
    public static ServiceProvider Build()
    {
        ServiceCollection services = [];
        App.ConfigureServices(services);

        string folder = Path.Combine(Path.GetTempPath(), "enigma-tasks-app-tests", Guid.NewGuid().ToString("N"));
        services.AddSingleton(new DataLocation(
            Path.Combine(folder, "settings.json"),
            Path.Combine(folder, "tasks.db"),
            Path.Combine(folder, "lists")));

        return services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateOnBuild = true,
            ValidateScopes = true,
        });
    }
}
