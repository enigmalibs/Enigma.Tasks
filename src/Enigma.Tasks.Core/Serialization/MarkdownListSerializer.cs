using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Enigma.Tasks.Core.Model;
using Enigma.Tasks.Core.Operations;

namespace Enigma.Tasks.Core.Serialization;

/// <summary>
/// Reads and writes the Markdown shape these lists were typed in by hand.
/// </summary>
/// <remarks>
/// <para>
/// Reading is deliberately forgiving — <c>*</c> and <c>+</c> bullets, a missing checkbox, deeper
/// headings, Windows line endings, prose around the list — because what gets pasted in is
/// whatever someone wrote in a notes app. Writing always produces the one canonical form, so a
/// round trip tidies a hand-written file up:
/// </para>
/// <code>
/// # Liste Judith
///
/// ## Habits
///
/// - [ ] Bodys
/// - [x] Chaussettes
/// </code>
/// <para>
/// Markdown carries no identifiers, so every list read from it is given fresh ones. That is the
/// one thing this format loses compared with JSON, and the reason JSON is what a list is saved
/// as.
/// </para>
/// </remarks>
public sealed partial class MarkdownListSerializer
{
    private readonly ListOperations _operations;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="operations">Used to build the list, which is where identifiers come from.</param>
    public MarkdownListSerializer(ListOperations operations)
    {
        ArgumentNullException.ThrowIfNull(operations);
        _operations = operations;
    }

    /// <summary>
    /// Reads a list out of Markdown.
    /// </summary>
    /// <param name="text">The text to read.</param>
    /// <returns>The list.</returns>
    /// <exception cref="ListValidationException">
    /// The text holds nothing that looks like a list.
    /// </exception>
    public TaskList Parse(string? text)
    {
        string source = (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');

        string name = string.Empty;
        List<(string Name, List<(string Text, bool Done)> Items)> categories = [];

        foreach (string raw in source.Split('\n'))
        {
            string line = raw.Trim();

            if (line.Length == 0)
            {
                continue;
            }

            Match heading = HeadingPattern().Match(line);

            if (heading.Success)
            {
                string title = heading.Groups[2].Value.Trim();

                if (heading.Groups[1].Value.Length == 1)
                {
                    // Only the first title wins: a second "# …" further down is prose, not a
                    // second list.
                    if (name.Length == 0)
                    {
                        name = title;
                    }
                }
                else
                {
                    categories.Add((title, []));
                }

                continue;
            }

            Match bullet = BulletPattern().Match(line);

            if (!bullet.Success)
            {
                // Anything else is prose around the list, and is ignored.
                continue;
            }

            string label = bullet.Groups[2].Value.Trim();

            if (label.Length == 0)
            {
                continue;
            }

            if (categories.Count == 0)
            {
                categories.Add((ListSchema.LooseCategoryName, []));
            }

            string mark = bullet.Groups[1].Value;
            categories[^1].Items.Add((label, mark is "x" or "X"));
        }

        if (categories.Count == 0 && name.Length == 0)
        {
            throw new ListValidationException(new ListValidationError(
                "empty-markdown",
                string.Empty,
                "Aucune liste trouvée dans ce texte. Attendu : « # Titre », « ## Catégorie » " +
                "et « - [ ] élément »."));
        }

        TaskList list = _operations.CreateList(name);

        foreach ((string categoryName, List<(string Text, bool Done)> items) in categories)
        {
            TaskCategory category = _operations.AddCategory(list, categoryName);

            foreach ((string itemText, bool done) in items)
            {
                TaskItem? item = _operations.AddItem(list, category.Id, itemText);

                if (item is not null)
                {
                    item.Done = done;
                }
            }
        }

        return list;
    }

    /// <summary>
    /// Writes a list in the canonical Markdown shape.
    /// </summary>
    /// <param name="list">The list to write.</param>
    /// <returns>The Markdown, ending with a single line feed.</returns>
    public static string Write(TaskList list)
    {
        ArgumentNullException.ThrowIfNull(list);

        StringBuilder builder = new();
        builder.Append("# ").Append(list.Name).Append("\n\n");

        foreach (TaskCategory category in list.Categories)
        {
            builder.Append("## ").Append(category.Name).Append("\n\n");

            foreach (TaskItem item in category.Items)
            {
                builder.Append("- [").Append(item.Done ? 'x' : ' ').Append("] ").Append(item.Text).Append('\n');
            }

            builder.Append('\n');
        }

        // The canonical form ends with exactly one line feed, whatever the platform: this text
        // travels between machines as often as the JSON does.
        return builder.ToString()[..^1];
    }

    /// <summary>
    /// A heading. The hashes must be followed by a space or by nothing at all, so a <c>#tag</c>
    /// in the middle of a line of prose is not mistaken for one.
    /// </summary>
    /// <returns>The compiled pattern.</returns>
    [GeneratedRegex(@"^(#{1,6})(?:\s+(.*))?$")]
    private static partial Regex HeadingPattern();

    /// <summary>
    /// A bullet, with or without a checkbox, under any of the three Markdown bullet characters.
    /// </summary>
    /// <returns>The compiled pattern.</returns>
    [GeneratedRegex(@"^[-*+]\s+(?:\[([ xX])\]\s*)?(.*)$")]
    private static partial Regex BulletPattern();
}
