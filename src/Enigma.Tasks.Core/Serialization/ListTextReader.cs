using System;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Serialization;

/// <summary>
/// Reads a list out of text without being told which format it is in.
/// </summary>
/// <remarks>
/// The rule is the web app's, and it is the right one for the gesture it serves: when someone
/// pastes a list or drops a file, an opening brace means JSON and anything else is Markdown.
/// Guessing by file extension would fail exactly where it matters — a <c>.txt</c> full of
/// bullets, a JSON payload pasted out of a chat window.
/// </remarks>
public sealed class ListTextReader
{
    private readonly ListJsonSerializer _json;
    private readonly MarkdownListSerializer _markdown;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="json">The JSON reader.</param>
    /// <param name="markdown">The Markdown reader.</param>
    public ListTextReader(ListJsonSerializer json, MarkdownListSerializer markdown)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(markdown);

        _json = json;
        _markdown = markdown;
    }

    /// <summary>
    /// Says which format a piece of text is in.
    /// </summary>
    /// <param name="text">The text to look at.</param>
    /// <returns>The format it will be read as.</returns>
    public static ListFormat DetectFormat(string? text)
        => (text ?? string.Empty).TrimStart().StartsWith('{') ? ListFormat.Json : ListFormat.Markdown;

    /// <summary>
    /// Reads a list out of text in either format.
    /// </summary>
    /// <param name="text">The text to read.</param>
    /// <returns>The list.</returns>
    /// <exception cref="ListValidationException">
    /// The text is neither a readable list file nor anything that looks like a Markdown list.
    /// </exception>
    public TaskList Parse(string? text)
        => DetectFormat(text) == ListFormat.Json ? _json.Deserialize(text ?? string.Empty) : _markdown.Parse(text);
}
