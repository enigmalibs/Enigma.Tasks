using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// A list as the <see cref="ServerCopy"/> writes it.
/// </summary>
/// <remarks>
/// Not the format of the exported files, whose reader trims, refuses and gives new identities: here a list has to come
/// back as it went in. The same list always gives the same text, so two texts can be compared instead of two lists.
/// </remarks>
/// <param name="Name">Its name.</param>
/// <param name="Categories">Its categories, in order.</param>
internal sealed record KeptList(string Name, IReadOnlyList<KeptList.Category> Categories)
{
    /// <summary>
    /// Writes a list.
    /// </summary>
    /// <param name="list">The list.</param>
    /// <returns>Its text.</returns>
    public static string Write(TaskList list)
        => JsonSerializer.Serialize(
            new KeptList(list.Name, [.. list.Categories.Select(category => new Category(
                category.Id,
                category.Name,
                [.. category.Items.Select(item => new Item(item.Id, item.Text, item.Done))]))]),
            ServerCopyJsonContext.Default.KeptList);

    /// <summary>
    /// Reads a list back.
    /// </summary>
    /// <param name="text">What <see cref="Write"/> returned.</param>
    /// <returns>The list.</returns>
    public static TaskList Read(string text)
    {
        KeptList kept = JsonSerializer.Deserialize(text, ServerCopyJsonContext.Default.KeptList)!;

        return new TaskList(kept.Name, kept.Categories.Select(category => new TaskCategory(
            category.Id,
            category.Name,
            category.Items.Select(item => new TaskItem(item.Id, item.Text, item.Done)))));
    }

    /// <summary>
    /// One of its categories.
    /// </summary>
    /// <param name="Id">Its identity.</param>
    /// <param name="Name">Its name.</param>
    /// <param name="Items">Its items, in order.</param>
    internal sealed record Category(string Id, string Name, IReadOnlyList<Item> Items);

    /// <summary>
    /// One item of a category.
    /// </summary>
    /// <param name="Id">Its identity.</param>
    /// <param name="Text">What it says.</param>
    /// <param name="Done">Whether it is ticked.</param>
    internal sealed record Item(string Id, string Text, bool Done);
}
