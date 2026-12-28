using System;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Navigation;

namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// The pages above the first one of the Lists and Catalogs tabs. A list left open there, or items being picked
/// for one, belong to the database they were read from, and would be saved to the one that takes its place.
/// </summary>
public sealed class TabPages : IOpenPages
{
    private readonly INavigationService _navigation;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="navigation">Moves between the pages.</param>
    public TabPages(INavigationService navigation)
    {
        ArgumentNullException.ThrowIfNull(navigation);

        _navigation = navigation;
    }

    /// <inheritdoc />
    public async Task LeaveAsync()
    {
        await _navigation.ResetToAsync(ShellPage.Lists);
        await _navigation.ResetToAsync(ShellPage.Catalogs);
    }
}
