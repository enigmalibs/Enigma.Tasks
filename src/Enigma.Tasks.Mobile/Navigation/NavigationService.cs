using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.Tasks.Core.Services;
using Enigma.Tasks.Mobile.Resources;
using Enigma.Tasks.Mobile.Services;

namespace Enigma.Tasks.Mobile.Navigation;

/// <summary>
/// Default <see cref="INavigationService"/>, over the <see cref="ShellTabbedPage"/> the current activity
/// hosts.
/// </summary>
public sealed class NavigationService : INavigationService
{
    /// <summary>
    /// The size of a tab's icon, which is the bar's own.
    /// </summary>
    private const double TabIconSize = 24;

    private readonly IPageFactory _pages;
    private readonly IDialogService _dialogs;
    private readonly BackgroundTasks _background;
    private ShellTabbedPage? _root;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="pages">Builds the pages.</param>
    /// <param name="dialogs">Takes the back button first while a dialog is open.</param>
    /// <param name="background">Watches what is not waited for.</param>
    public NavigationService(IPageFactory pages, IDialogService dialogs, BackgroundTasks background)
    {
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(background);

        _pages = pages;
        _background = background;
        _dialogs = dialogs;
    }

    /// <inheritdoc />
    public ShellTabbedPage CreateRoot()
    {
        // In the order of ShellTab.
        ShellTabbedPage root = new(
            _dialogs.TryCancel,
            _background,
            CreateStack(ShellPage.Lists, Strings.ListsHeader, PhosphorIcon.ListChecks),
            CreateStack(ShellPage.Catalogs, Strings.CatalogsHeader, PhosphorIcon.Books),
            CreateStack(ShellPage.Settings, Strings.SettingsHeader, PhosphorIcon.Gear));

        _root = root;

        return root;
    }

    /// <inheritdoc />
    public Task PushAsync(ShellPage page, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        ShellTab tab = TabOf(page);
        Root.SelectedTab = tab;

        return page == FirstPageOf(tab) ? ReturnToFirstPageAsync(Root, tab) : Root.StackOf(tab).PushAsync(_pages.Create(page));
    }

    /// <inheritdoc />
    /// <remarks>
    /// The pages under the top one are removed first, without animation, so the one transition shown
    /// goes from the top page straight back to where the user lands.
    /// </remarks>
    public Task GoBackAsync(ShellTab tab, int pages = 1, CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        NavigationPage stack = Root.StackOf(tab);
        int leaving = Math.Min(pages, stack.StackDepth - 1);

        if (leaving < 1)
        {
            return Task.CompletedTask;
        }

        Page[] below = [.. stack.NavigationStack.Skip(stack.StackDepth - leaving).SkipLast(1)];

        foreach (Page page in below)
        {
            stack.RemovePage(page);
        }

        return Root.SelectedTab == tab ? stack.PopAsync() : stack.PopAsync(null);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The page is pushed first and the pages in between removed after, without animation: one
    /// forward transition, rather than a pop to the first page followed by a push.
    /// </remarks>
    public async Task ResetToAsync(ShellPage page, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ShellTab tab = TabOf(page);

        if (page == FirstPageOf(tab))
        {
            // The database can be changed before there is a screen, and then there is nothing to leave.
            if (_root is not null)
            {
                await ReturnToFirstPageAsync(_root, tab);
            }

            return;
        }

        NavigationPage stack = Root.StackOf(tab);
        Page[] between = [.. stack.NavigationStack.Skip(1)];

        await stack.PushAsync(_pages.Create(page));

        foreach (Page old in between)
        {
            stack.RemovePage(old);
        }
    }

    private static ShellTab TabOf(ShellPage page) => page switch
    {
        ShellPage.Lists or ShellPage.Checklist or ShellPage.ChooseCatalog or ShellPage.PickItems => ShellTab.Lists,
        ShellPage.Catalogs or ShellPage.Catalog => ShellTab.Catalogs,
        ShellPage.Settings or ShellPage.RemoteDatabase => ShellTab.Settings,
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "Unknown page."),
    };

    private static ShellPage FirstPageOf(ShellTab tab) => tab switch
    {
        ShellTab.Lists => ShellPage.Lists,
        ShellTab.Catalogs => ShellPage.Catalogs,
        ShellTab.Settings => ShellPage.Settings,
        _ => throw new ArgumentOutOfRangeException(nameof(tab), tab, "Unknown tab."),
    };

    /// <summary>
    /// Leaves every page above a tab's first one, with a transition only where it can be seen.
    /// </summary>
    private static Task ReturnToFirstPageAsync(ShellTabbedPage root, ShellTab tab)
        => root.SelectedTab == tab ? root.StackOf(tab).PopToRootAsync() : root.StackOf(tab).PopToRootAsync(null);

    private NavigationPage CreateStack(ShellPage first, string name, PhosphorIcon icon)
    {
        NavigationPage stack = new()
        {
            Content = _pages.Create(first),
            Header = name,
            Icon = new Icon { Kind = icon, Size = TabIconSize },
        };

        // Another tab is shown: only the stack hears of it, and not the page on top of it.
        stack.NavigatedFrom += (_, _) => (stack.NavigationStack.LastOrDefault()?.DataContext as ILeavable)?.OnLeft();

        return stack;
    }

    private ShellTabbedPage Root
        => _root ?? throw new InvalidOperationException("The navigation stacks have not been created yet.");
}
