using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// What is being dragged on a checklist page, a row or a card, and the gap it would drop in.
/// </summary>
/// <remarks>
/// The gesture itself lives in the view, as a pointer knows about pixels and not about lists, and everything
/// it decides arrives here as "over this row, on this side". The move stays in the model, which is what makes
/// dragging testable without a pointer.
/// </remarks>
public sealed class ReorderDrag
{
    private readonly IListEditor _editor;
    private readonly IList<CategoryCardViewModel> _cards;

    private object? _dragged;
    private object? _target;
    private bool _below;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="editor">Moves what is dropped.</param>
    /// <param name="cards">The page's cards, in the order they are shown.</param>
    public ReorderDrag(IListEditor editor, IList<CategoryCardViewModel> cards)
    {
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(cards);

        _editor = editor;
        _cards = cards;
    }

    /// <summary>
    /// Occurs when a drop has moved something, and the cards no longer show the list as it is.
    /// </summary>
    public event EventHandler? Moved;

    /// <summary>
    /// Gets a value indicating whether a row or a card is currently being dragged.
    /// </summary>
    public bool IsActive => _dragged is not null;

    /// <summary>
    /// Picks a row up.
    /// </summary>
    /// <param name="row">The row being dragged.</param>
    public void Begin(ItemRowViewModel row)
    {
        ArgumentNullException.ThrowIfNull(row);

        Cancel();
        _dragged = row;
        row.IsDragged = true;
    }

    /// <summary>
    /// Picks a card up.
    /// </summary>
    /// <param name="card">The card being dragged.</param>
    public void Begin(CategoryCardViewModel card)
    {
        ArgumentNullException.ThrowIfNull(card);

        Cancel();
        _dragged = card;
        card.IsDragged = true;
    }

    /// <summary>
    /// Says the pointer is over a row, on one side of it.
    /// </summary>
    /// <param name="row">The row under the pointer.</param>
    /// <param name="below">Whether the pointer is past its middle.</param>
    public void Over(ItemRowViewModel row, bool below)
    {
        ArgumentNullException.ThrowIfNull(row);

        if (_dragged is not ItemRowViewModel)
        {
            return;
        }

        ClearIndicators();
        _target = row;
        _below = below;
        row.DropAbove = !below;
        row.DropBelow = below;
    }

    /// <summary>
    /// Says the pointer is over a card: over its body when a row is being dragged, or over one side of it
    /// when a card is.
    /// </summary>
    /// <param name="card">The card under the pointer.</param>
    /// <param name="below">Whether the pointer is past its middle. Ignored for a row.</param>
    public void Over(CategoryCardViewModel card, bool below)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (_dragged is null)
        {
            return;
        }

        ClearIndicators();
        _target = card;
        _below = below;

        if (_dragged is ItemRowViewModel)
        {
            card.DropInto = true;
        }
        else
        {
            card.DropAbove = !below;
            card.DropBelow = below;
        }
    }

    /// <summary>
    /// Drops whatever was picked up where the last <c>Over</c> said.
    /// </summary>
    /// <returns><see langword="true"/> when something actually moved.</returns>
    public bool Drop()
    {
        object? dragged = _dragged;
        object? target = _target;
        bool below = _below;

        Cancel();

        bool moved = (dragged, target) switch
        {
            (ItemRowViewModel row, ItemRowViewModel over) => DropOnRow(row, over, below),
            (ItemRowViewModel row, CategoryCardViewModel card) =>
                _editor.MoveItemToSlot(row.Item, card.Category, card.Items.Count),
            (CategoryCardViewModel card, CategoryCardViewModel over) => DropOnCard(card, over, below),
            _ => false,
        };

        if (moved)
        {
            Moved?.Invoke(this, EventArgs.Empty);
        }

        return moved;
    }

    /// <summary>
    /// Puts down whatever was picked up, changing nothing: what Escape and a lost pointer both mean.
    /// </summary>
    public void Cancel()
    {
        ClearIndicators();

        switch (_dragged)
        {
            case ItemRowViewModel row:
                row.IsDragged = false;
                break;

            case CategoryCardViewModel card:
                card.IsDragged = false;
                break;
        }

        _dragged = null;
        _target = null;
        _below = false;
    }

    private bool DropOnRow(ItemRowViewModel row, ItemRowViewModel over, bool below)
    {
        if (_cards.FirstOrDefault(card => card.Items.Contains(over)) is not { } destination)
        {
            return false;
        }

        // A slot is a gap between rows as they are drawn, above the row under the pointer or below it, which
        // is exactly the convention MoveItemToSlot expects.
        int slot = destination.Items.IndexOf(over) + (below ? 1 : 0);

        return _editor.MoveItemToSlot(row.Item, destination.Category, slot);
    }

    private bool DropOnCard(CategoryCardViewModel card, CategoryCardViewModel over, bool below)
    {
        int index = _cards.IndexOf(over);

        return index >= 0 && _editor.MoveCategoryToSlot(card.Category, index + (below ? 1 : 0));
    }

    private void ClearIndicators()
    {
        foreach (CategoryCardViewModel card in _cards)
        {
            card.DropAbove = false;
            card.DropBelow = false;
            card.DropInto = false;

            foreach (ItemRowViewModel row in card.Items)
            {
                row.DropAbove = false;
                row.DropBelow = false;
            }
        }
    }
}
