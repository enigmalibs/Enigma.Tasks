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
            || Children.OfType<ScrollViewer>().FirstOrDefault() is not { Content: Control content } scroller
            || this.TranslatePoint(finger, container) is not { } grabbed
            || container.TranslatePoint(default, content) is not { } place)
        {
            return false;
        }

        _drag = new Drag(item, container, scroller, content, finger, grabbed.Y, place.Y, FindGaps(content, item, container));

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

        Gap nearest = drag.Gaps.MinBy(gap => Math.Abs(gap.Y - at.Y));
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
        if (End() is { Target: { } gap } drag)
        {
            gap.Owner.Drop(drag.Item, gap.SlotIndex);
        }
    }

    /// <summary>
    /// Puts what is dragged back where it was.
    /// </summary>
    internal void PutBack() => End();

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
                    from >= 0 && (slot == from || slot == from + 1)));
            }
        }

        return gaps;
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
        drag.Scroller.Offset = before.WithY(before.Y + (Math.Clamp(pull / EdgeHeight, -1, 1) * ScrollStep));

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
    /// <param name="IsWhereItWas">Whether dropping there moves nothing.</param>
    private readonly record struct Gap(IReorderTarget Owner, int SlotIndex, Point At, double Width, bool IsWhereItWas)
    {
        public double X => At.X;

        public double Y => At.Y;
    }

    /// <summary>
    /// What is being dragged.
    /// </summary>
    private sealed class Drag(
        object item,
        Control container,
        ScrollViewer scroller,
        Control content,
        Point start,
        double grabbed,
        double place,
        IReadOnlyList<Gap> gaps)
    {
        public object Item => item;

        public Control Container => container;

        public ScrollViewer Scroller => scroller;

        public Control Content => content;

        /// <summary>Gets where the finger was, in the area, as the card was lifted.</summary>
        public Point Start { get; } = start;

        /// <summary>Gets how far down the card the finger holds it.</summary>
        public double Grabbed => grabbed;

        /// <summary>Gets where the top of the card is in the content, its drag aside.</summary>
        public double Place => place;

        /// <summary>Gets everywhere it can go. Never empty: there is at least where it was.</summary>
        public IReadOnlyList<Gap> Gaps => gaps;

        /// <summary>Gets the card and what it is in, up to the content.</summary>
        public IReadOnlyList<Visual> Raised { get; } =
            [.. container.GetSelfAndVisualAncestors().TakeWhile(visual => visual != content)];

        /// <summary>Gets or sets where the finger is, in the area.</summary>
        public Point Finger { get; set; }

        /// <summary>Gets or sets the gap the line shows; none when dropping there moves nothing.</summary>
        public Gap? Target { get; set; }
    }
}
