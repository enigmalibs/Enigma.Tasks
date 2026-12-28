using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Mobile.Navigation;
using Enigma.Tasks.Mobile.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Mobile.UnitTests;

/// <summary>
/// What the phone leaves when another database takes the place of the one in use.
/// </summary>
public sealed class TabPagesTests
{
    [Fact]
    public async Task AChangeOfDatabase_SendsBothTabsBackToTheirFirstPage()
    {
        using TempApp app = new(RecordingNavigation.Register);

        await app.Get<IDatabaseSwitcher>().UseAsync(DatabaseKind.Remote, TestContext.Current.CancellationToken);

        Assert.Equal([ShellPage.Lists, ShellPage.Catalogs], ((RecordingNavigation)app.Get<INavigationService>()).Resets);
    }
}
