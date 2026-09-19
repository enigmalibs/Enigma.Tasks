using System;
using System.IO;
using Enigma.Tasks.Core.Identity;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// The reference material every serialisation test works from.
/// </summary>
public static class TestLists
{
    /// <summary>
    /// Gets the path of the reference list, as the Listes web app exported it.
    /// </summary>
    public static string JudithJsonPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "liste-judith.json");

    /// <summary>
    /// Reads the reference list's text exactly as it sits on disk — no BOM, LF endings, no
    /// trailing newline.
    /// </summary>
    /// <returns>The file's text.</returns>
    public static string ReadJudithJson() => File.ReadAllText(JudithJsonPath);

    /// <summary>
    /// Gets the path of the reference list in the Markdown shape it was originally typed in.
    /// </summary>
    public static string JudithMarkdownPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "liste-judith.md");

    /// <summary>
    /// Reads the reference Markdown list exactly as it sits on disk.
    /// </summary>
    /// <returns>The file's text.</returns>
    public static string ReadJudithMarkdown() => File.ReadAllText(JudithMarkdownPath);

    /// <summary>
    /// Builds a small list with known identifiers: two categories, three items, one of them
    /// ticked.
    /// </summary>
    /// <param name="ids">The generator to mint its identifiers with.</param>
    /// <returns>The list.</returns>
    public static TaskList Sample(IListIdGenerator ids)
    {
        ListOperations operations = new(ids);
        TaskList list = operations.CreateList("Essai");

        TaskCategory first = operations.AddCategory(list, "Habits");
        TaskCategory second = operations.AddCategory(list, "Dormir");

        operations.AddItem(list, first.Id, "Bodys");
        operations.AddItem(list, first.Id, "Chaussettes");
        operations.AddItem(list, second.Id, "Doudou");

        ListOperations.Toggle(list, first.Items[1].Id, true);

        return list;
    }
}
