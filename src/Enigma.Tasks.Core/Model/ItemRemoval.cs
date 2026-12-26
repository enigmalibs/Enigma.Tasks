namespace Enigma.Tasks.Core.Model;

/// <summary>
/// An item that was removed.
/// </summary>
/// <param name="CategoryId">The category it was in.</param>
/// <param name="Index">The position it was at inside that category.</param>
/// <param name="Item">The item itself.</param>
public sealed record ItemRemoval(string CategoryId, int Index, TaskItem Item) : ListRemoval
{
    /// <inheritdoc />
    public override string Label => Item.Text;
}
