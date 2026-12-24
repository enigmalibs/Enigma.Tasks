using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.Tasks.Desktop.ViewModels;

/// <summary>
/// Base class for the ViewModel behind a navigable page.
/// </summary>
/// <remarks>
/// Page ViewModels are registered as singletons while their views are transient, so a page
/// revisited through the rail is a fresh control re-attached to the state it had.
/// </remarks>
public abstract class PageViewModelBase : ViewModelBase, INavigationViewModel
{
    /// <inheritdoc />
    public virtual Task OnAppearingAsync(object? parameter = null) => Task.CompletedTask;

    /// <inheritdoc />
    public virtual Task<bool> OnDisappearingAsync() => Task.FromResult(true);
}
