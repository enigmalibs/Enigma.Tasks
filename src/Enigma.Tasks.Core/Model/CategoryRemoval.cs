namespace Enigma.Tasks.Core.Model;

/// <summary>
/// A category that was removed, with the items it held.
/// </summary>
/// <param name="Index">The position it was at.</param>
/// <param name="Category">The category itself.</param>
public sealed record CategoryRemoval(int Index, TaskCategory Category) : ListRemoval
{
    /// <inheritdoc />
    public override string Label => Category.Name;
}
