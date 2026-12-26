using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.ViewModels;
using Enigma.Tasks.Mobile.Views;

namespace Enigma.Tasks.Mobile.UnitTests.Infrastructure;

/// <summary>
/// What a test of a drag looks for on the screen.
/// </summary>
internal static class ReorderExtensions
{
    extension(TempApp app)
    {
        /// <summary>
        /// Shows the application on a phone-sized screen, with its lists read.
        /// </summary>
        /// <returns>The screen.</returns>
        public async Task<Window> ShowAsync()
        {
            ShellView shell = App.CreateShell(app.Services);
            Window window = new() { Width = 400, Height = 800, Content = shell };
            window.Show();
            await app.Get<ShellViewModel>().InitializeAsync();
            Finger.Settle(window);

            return window;
        }
    }

    extension(Window window)
    {
        /// <summary>
        /// Gets the part of the page that is shown where things can be dragged.
        /// </summary>
        public ReorderArea Area
            => window.GetVisualDescendants().OfType<ReorderArea>().Single(area => area.IsEffectivelyVisible);

        /// <summary>
        /// Gets the line that shows where a drop goes.
        /// </summary>
        public Border DropLine => window.Area.Children.OfType<Border>().Single();

        /// <summary>
        /// Gets the page's scroller.
        /// </summary>
        public ScrollViewer Scroller => window.Area.Children.OfType<ScrollViewer>().Single();

        /// <summary>
        /// Gets whether a card or a row is being dragged.
        /// </summary>
        public bool IsDragging
            => window.GetVisualDescendants().OfType<Control>().Any(control => control.Classes.Contains("dragged"));
    }

    extension(Control control)
    {
        /// <summary>
        /// Gets what an <c>ItemsControl</c> put the control in, which is what a drag moves.
        /// </summary>
        public Control ItemContainer
            => control.GetSelfAndVisualAncestors()
                .OfType<Control>()
                .First(ancestor => ItemsControl.ItemsControlFromItemContainer(ancestor) is not null);
    }
}
