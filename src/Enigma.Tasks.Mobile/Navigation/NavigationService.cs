using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// Default <see cref="INavigationService"/>, over the <see cref="ShellNavigationPage"/> the current
/// activity hosts.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly IPageFactory _pages;
    private readonly IDialogService _dialogs;
    private ShellNavigationPage? _root;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="pages">Builds the pages.</param>
    /// <param name="dialogs">Takes the back button first while a dialog is open.</param>
    public NavigationService(IPageFactory pages, IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(dialogs);

        _pages = pages;
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public ShellNavigationPage CreateRoot()
    {
        ShellNavigationPage root = new(_dialogs.TryCancel)
        {
            Content = _pages.Create(ShellPage.Lists),
        };

        _root = root;

        return root;
    }

    /// <inheritdoc />
    public Task PushAsync(ShellPage page)
        => Root.PushAsync(_pages.Create(page));

    /// <inheritdoc />
    public Task GoBackAsync()
        => Root.StackDepth > 1 ? Root.PopAsync() : Task.CompletedTask;

    /// <inheritdoc />
    /// <remarks>
    /// The pages under the top one are removed first, without animation, so the one transition shown
    /// goes from the top page straight back to where the user lands.
    /// </remarks>
    public Task GoBackAsync(int pages)
    {
        ShellNavigationPage root = Root;
        int leaving = Math.Min(pages, root.StackDepth - 1);

        if (leaving < 1)
        {
            return Task.CompletedTask;
        }

        Page[] below = [.. root.NavigationStack.Skip(root.StackDepth - leaving).SkipLast(1)];

        foreach (Page page in below)
        {
            root.RemovePage(page);
        }

        return root.PopAsync();
    }

    /// <inheritdoc />
    /// <remarks>
    /// The page is pushed first and the pages in between removed after, without animation: one
    /// forward transition, rather than a pop to the root followed by a push. The Lists page is the root
    /// itself, so it is returned to rather than shown a second time above itself.
    /// </remarks>
    public async Task ResetToAsync(ShellPage page)
    {
        ShellNavigationPage root = Root;

        if (page == ShellPage.Lists)
        {
            await GoBackAsync(root.StackDepth - 1);

            return;
        }

        Page[] between = [.. root.NavigationStack.Skip(1)];

        await root.PushAsync(_pages.Create(page));

        foreach (Page old in between)
        {
            root.RemovePage(old);
        }
    }

    private ShellNavigationPage Root
        => _root ?? throw new InvalidOperationException("The navigation stack has not been created yet.");
}
