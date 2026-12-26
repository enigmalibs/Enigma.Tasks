using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Enigma.Tasks.Mobile.ViewModels;

namespace Enigma.Tasks.Mobile.Views;

/// <summary>
/// Goes around a page's scroller, and lets the user put what it shows in order: hold a card, then drag it.
/// </summary>
/// <remarks>
/// <para>
/// The card follows the finger, over the others, and a line shows the gap it would go to: the one nearest to
/// the finger. Nothing else moves, so the gaps are measured once. Near the top and the bottom, the page
/// scrolls.
/// </para>
/// <para>
/// The cards may fold as one of them is picked up, and unfold afterwards. The page is then scrolled so that
/// the card stays under the finger both times: one that is held and let go must not end up elsewhere.
/// </para>
/// <para>
/// What can be dragged is said in the page, with <see cref="IsGripProperty"/>. Where it can go is said by the
/// ViewModels: every <c>ItemsControl</c> whose DataContext is an <see cref="IReorderTarget"/> that takes it.
/// </para>
/// </remarks>
public sealed class ReorderArea : Panel
{
    /// <summary>
    /// Whether holding a control drags the card or the row it is in.
    /// </summary>
    public static readonly AttachedProperty<bool> IsGripProperty =
        AvaloniaProperty.RegisterAttached<ReorderArea, Control, bool>("IsGrip");

    /// <summary>
    /// How near to the top or the bottom the finger makes the page scroll.
    /// </summary>
    private const double EdgeHeight = 72;

    /// <summary>
    /// How far the finger goes towards an edge before the page scrolls, so that a card lifted there stays put.
    /// </summary>
    private const double EdgeSlack = 8;

    /// <summary>
    /// How far the page scrolls at each <see cref="ScrollInterval"/>, with the finger at the very edge.
    /// </summary>
    private const double ScrollStep = 14;

    private const double LineHeight = 4;

    private static readonly TimeSpan ScrollInterval = TimeSpan.FromMilliseconds(16);

    private readonly DispatcherTimer _scrolling;
    private readonly Border _line;
    private Drag? _drag;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public ReorderArea()
    {
        _line = new Border
        {
            Classes = { "dropline" },
            Height = LineHeight,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false,
            IsVisible = false,
            ZIndex = 1,
        };
        _scrolling = new DispatcherTimer { Interval = ScrollInterval };
        _scrolling.Tick += (_, _) => ScrollNearAnEdge();

        ClipToBounds = true;
        Children.Add(_line);
        GestureRecognizers.Add(new HoldDragRecognizer(this));
    }

    /// <summary>
    /// Says whether holding a control drags the card or the row it is in.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    public static bool GetIsGrip(Control control)
    {
        ArgumentNullException.ThrowIfNull(control);

        return control.GetValue(IsGripProperty);
    }

    /// <summary>
    /// Chooses whether holding a control drags the card or the row it is in.
    /// </summary>
    /// <param name="control">The control.</param>
    /// <param name="value"><see langword="true"/> when it does.</param>
    public static void SetIsGrip(Control control, bool value)
    {
        ArgumentNullException.ThrowIfNull(control);

        control.SetValue(IsGripProperty, value);
    }

    /// <summary>
    /// Says whether the finger is on something that can be dragged.
    /// </summary>
    /// <param name="source">What the finger hit.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool IsOnGrip(Visual source) => GripAt(source) is not null;

    /// <summary>
    /// Picks up the card or the row under the finger.
    /// </summary>
    /// <param name="source">What the finger hit.</param>
    /// <param name="finger">Where the finger is, in this control.</param>
    /// <returns><see langword="true"/> when there was something to pick up.</returns>
    internal bool Lift(Visual source, Point finger)
    {
        PutBack();

        if (GripAt(source) is not { DataContext: { } item } grip
            || ContainerOf(grip, item) is not { } container
            || ItemsControl.ItemsControlFromItemContainer(container) is not { DataContext: IReorderTarget owner } group
            || Children.OfType<ScrollViewer>().FirstOrDefault() is not { Content: Control content } scroller
            || this.TranslatePoint(finger, container) is not { } grabbed)
        {
            return false;
        }

        Vector offset = scroller.Offset;
        double height = content.DesiredSize.Height;

        owner.SetDragging(true);
        scroller.UpdateLayout();

        Folding? folding = content.DesiredSize.Height < height
            ? new Folding(offset, content.Margin, Lengthen(scroller, content, container, finger.Y - grabbed.Y))
            : null;

        _drag = new Drag(item, container, group, owner, scroller, content, finger, grabbed.Y)
        {
            Place = container.TranslatePoint(default, content)?.Y ?? 0,
            Gaps = FindGaps(content, item, container),
            Folding = folding,
        };

        container.Classes.Add("dragged");

        // All the way up: a row is drawn over the next card too, not only over the next row.
        foreach (Visual raised in _drag.Raised)
        {
            raised.ZIndex = 1;
        }

        _scrolling.Start();
        Follow(finger);

        return true;
    }

    /// <summary>
    /// Moves what is dragged with the finger, and shows where it would go.
    /// </summary>
    /// <param name="finger">Where the finger is, in this control.</param>
    internal void Follow(Point finger)
    {
        if (_drag is not { } drag || this.TranslatePoint(finger, drag.Content) is not { } at)
        {
            return;
        }

        drag.Finger = finger;
        drag.Container.RenderTransform = new TranslateTransform(0, at.Y - drag.Grabbed - drag.Place);

        Gap nearest = drag.Gaps.MinBy(gap => gap.DistanceTo(at.Y));
        drag.Target = nearest.IsWhereItWas ? null : nearest;
        _line.IsVisible = drag.Target is not null;

        if (drag.Content.TranslatePoint(new Point(nearest.X, nearest.Y), this) is { } line)
        {
            _line.Width = nearest.Width;
            _line.Margin = new Thickness(line.X, line.Y - (LineHeight / 2), 0, 0);
        }
    }

    /// <summary>
    /// Leaves what is dragged where the line is.
    /// </summary>
    internal void Drop()
    {
        if (End() is { } drag)
        {
            Unfold(drag, moved: drag.Target is { } gap && gap.Owner.Drop(drag.Item, gap.SlotIndex));
        }
    }

    /// <summary>
    /// Puts what is dragged back where it was.
    /// </summary>
    internal void PutBack()
    {
        if (End() is { } drag)
        {
            Unfold(drag, moved: false);
        }
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        PutBack();
        base.OnDetachedFromVisualTree(e);
    }

    private static Control? GripAt(Visual source)
        => source.GetSelfAndVisualAncestors()
            .TakeWhile(visual => visual is not ReorderArea)
            .OfType<Control>()
            .FirstOrDefault(GetIsGrip);

    /// <summary>
    /// Finds what an <c>ItemsControl</c> put a card or a row in: that is what moves.
    /// </summary>
    private static Control? ContainerOf(Control grip, object item)
        => grip.GetSelfAndVisualAncestors()
            .OfType<Control>()
            .FirstOrDefault(control => ItemsControl.ItemsControlFromItemContainer(control) is { DataContext: IReorderTarget owner }
                && owner.CanTake(item));

    /// <summary>
    /// Measures every gap something can be dropped in, in the coordinates of the page's content, which
    /// scrolling does not change.
    /// </summary>
    private static List<Gap> FindGaps(Control content, object item, Control dragged)
    {
        List<Gap> gaps = [];

        foreach (ItemsControl group in content.GetSelfAndVisualDescendants().OfType<ItemsControl>())
        {
            if (group.DataContext is not IReorderTarget owner
                || !owner.CanTake(item)
                || group.TranslatePoint(default, content) is not { } origin)
            {
                continue;
            }

            if (!group.IsEffectivelyVisible)
            {
                // The card is folded: all of it stands for the end of the category.
                if (group.GetVisualAncestors().OfType<Control>().FirstOrDefault(control => control.IsEffectivelyVisible) is { } card
                    && card.TranslatePoint(default, content) is { } top)
                {
                    gaps.Add(new Gap(owner, group.ItemCount, top.WithY(top.Y + card.Bounds.Height), card.Bounds.Width, card.Bounds.Height, false));
                }

                continue;
            }

            int from = group.IndexFromContainer(dragged);
            double y = origin.Y;

            for (int slot = 0; slot <= group.ItemCount; slot++)
            {
                double margin = 0;

                // The top of a card, and the bottom of the last one.
                if (group.ContainerFromIndex(Math.Min(slot, group.ItemCount - 1)) is { } container)
                {
                    y = origin.Y + (container.TranslatePoint(default, group)?.Y ?? 0) + (slot < group.ItemCount ? 0 : container.Bounds.Height);
                    margin = (container as ContentPresenter)?.Child?.Margin.Bottom ?? 0;
                }

                gaps.Add(new Gap(
                    owner,
                    slot,
                    new Point(origin.X, y - (margin / 2)),
                    group.Bounds.Width,
                    0,
                    from >= 0 && (slot == from || slot == from + 1)));
            }
        }

        return gaps;
    }

    /// <summary>
    /// Scrolls the page until something is where it should be.
    /// </summary>
    /// <param name="scroller">The page's scroller.</param>
    /// <param name="control">What to scroll to.</param>
    /// <param name="top">Where its top should be, in this control.</param>
    private void ScrollTo(ScrollViewer scroller, Control control, double top)
    {
        if (control.TranslatePoint(default, this) is { } at)
        {
            scroller.Offset = scroller.Offset.WithY(scroller.Offset.Y + at.Y - top);
            scroller.UpdateLayout();
        }
    }

    /// <summary>
    /// Scrolls the folded page until the card is back under the finger, and makes it longer where it has become
    /// too short for that.
    /// </summary>
    /// <returns>What was added above and below the content.</returns>
    private Thickness Lengthen(ScrollViewer scroller, Control content, Control container, double top)
    {
        double offset = scroller.Offset.Y + (container.TranslatePoint(default, this)?.Y ?? top) - top;
        double most = content.DesiredSize.Height - scroller.Viewport.Height;
        Thickness added = offset < 0
            ? new Thickness(0, -offset, 0, 0)
            : new Thickness(0, 0, 0, Math.Max(0, offset - most));

        content.Margin += added;
        scroller.UpdateLayout();
        scroller.Offset = scroller.Offset.WithY(Math.Max(0, offset));
        scroller.UpdateLayout();

        return added;
    }

    /// <summary>
    /// Opens the cards that were folded for the drag. What was dropped stays under the finger; when nothing
    /// moved, the page goes back to where it was.
    /// </summary>
    private void Unfold(Drag drag, bool moved)
    {
        drag.Owner.SetDragging(false);

        if (drag.Folding is not { } folding)
        {
            return;
        }

        drag.Content.Margin = folding.Margin;
        drag.Scroller.UpdateLayout();

        // Another container than the one that was dragged: moving a card makes it a new one.
        if (moved && drag.Group.ContainerFromItem(drag.Item) is { } container)
        {
            ScrollTo(drag.Scroller, container, drag.Finger.Y - drag.Grabbed);
        }
        else
        {
            drag.Scroller.Offset = folding.Offset;
        }
    }

    private void ScrollNearAnEdge()
    {
        if (_drag is not { } drag || this.TranslatePoint(drag.Finger, drag.Scroller) is not { } at)
        {
            return;
        }

        double bottom = drag.Scroller.Bounds.Height - EdgeHeight;
        double moved = drag.Finger.Y - drag.Start.Y;
        double pull = at.Y < EdgeHeight && moved < -EdgeSlack ? at.Y - EdgeHeight
            : at.Y > bottom && moved > EdgeSlack ? at.Y - bottom
            : 0;
        Vector before = drag.Scroller.Offset;
        double y = before.Y + (Math.Clamp(pull / EdgeHeight, -1, 1) * ScrollStep);

        // As far as the cards go, not into what was added around them.
        Thickness added = drag.Folding?.Added ?? default;
        double last = drag.Scroller.Extent.Height - drag.Scroller.Viewport.Height - added.Bottom;
        drag.Scroller.Offset = before.WithY(pull < 0
            ? Math.Max(y, Math.Min(before.Y, added.Top))
            : Math.Min(y, Math.Max(before.Y, last)));

        if (drag.Scroller.Offset != before)
        {
            // The content is where the offset says only once it is laid out.
            drag.Scroller.UpdateLayout();
            Follow(drag.Finger);
        }
    }

    private Drag? End()
    {
        Drag? drag = _drag;
        _drag = null;
        _scrolling.Stop();
        _line.IsVisible = false;

        if (drag is not null)
        {
            drag.Container.Classes.Remove("dragged");
            drag.Container.ClearValue(RenderTransformProperty);

            foreach (Visual raised in drag.Raised)
            {
                raised.ClearValue(ZIndexProperty);
            }
        }

        return drag;
    }

    /// <summary>
    /// Somewhere a card or a row can go.
    /// </summary>
    /// <param name="Owner">Who holds the cards on both sides.</param>
    /// <param name="SlotIndex">Which of its gaps it is.</param>
    /// <param name="At">Its left end, in the content.</param>
    /// <param name="Width">How wide the cards are.</param>
    /// <param name="Height">How far above it the finger is already on it: a folded card, or nothing.</param>
    /// <param name="IsWhereItWas">Whether dropping there moves nothing.</param>
    private readonly record struct Gap(IReorderTarget Owner, int SlotIndex, Point At, double Width, double Height, bool IsWhereItWas)
    {
        public double X => At.X;

        public double Y => At.Y;

        public double DistanceTo(double y) => Math.Max(0, Math.Max(y - Y, Y - Height - y));
    }

    /// <summary>
    /// What the page was like before its cards folded.
    /// </summary>
    /// <param name="Offset">How far it was scrolled.</param>
    /// <param name="Margin">The space around its content.</param>
    /// <param name="Added">What was added to that space.</param>
    private sealed record Folding(Vector Offset, Thickness Margin, Thickness Added);

    /// <summary>
    /// What is being dragged.
    /// </summary>
    private sealed class Drag(
        object item,
        Control container,
        ItemsControl group,
        IReorderTarget owner,
        ScrollViewer scroller,
        Control content,
        Point start,
        double grabbed)
    {
        public object Item => item;

        public Control Container => container;

        /// <summary>Gets what shows the card and those beside it.</summary>
        public ItemsControl Group => group;

        /// <summary>Gets who holds the card, which is not always who takes it.</summary>
        public IReorderTarget Owner => owner;

        public ScrollViewer Scroller => scroller;

        public Control Content => content;

        /// <summary>Gets where the finger was, in the area, as the card was lifted.</summary>
        public Point Start { get; } = start;

        /// <summary>Gets how far down the card the finger holds it.</summary>
        public double Grabbed => grabbed;

        /// <summary>Gets where the top of the card is in the content, its drag aside.</summary>
        public required double Place { get; init; }

        /// <summary>Gets everywhere it can go. Never empty: there is at least where it was.</summary>
        public required IReadOnlyList<Gap> Gaps { get; init; }

        /// <summary>Gets what folding the cards changed; none when they did not fold.</summary>
        public required Folding? Folding { get; init; }

        /// <summary>Gets the card and what it is in, up to the content.</summary>
        public IReadOnlyList<Visual> Raised { get; } =
            [.. container.GetSelfAndVisualAncestors().TakeWhile(visual => visual != content)];

        /// <summary>Gets or sets where the finger is, in the area.</summary>
        public Point Finger { get; set; }

        /// <summary>Gets or sets the gap the line shows; none when dropping there moves nothing.</summary>
        public Gap? Target { get; set; }
    }
}
