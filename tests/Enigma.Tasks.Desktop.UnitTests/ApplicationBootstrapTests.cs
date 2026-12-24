using Avalonia;
using Enigma.Tasks.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Desktop.UnitTests;

/// <summary>
/// Smoke test proving the application's <see cref="AppBuilder"/> can be constructed, which is
/// what every headless test below builds on.
/// </summary>
public sealed class ApplicationBootstrapTests
{
    [Fact]
    public void BuildAvaloniaApp_ReturnsAConfiguredBuilder()
    {
        AppBuilder builder = global::Enigma.Tasks.Desktop.Program.BuildAvaloniaApp();

        Assert.NotNull(builder);
        Assert.Equal(typeof(global::Enigma.Tasks.Desktop.App), builder.ApplicationType);
    }
}
