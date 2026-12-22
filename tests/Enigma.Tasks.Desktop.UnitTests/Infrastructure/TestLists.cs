using System;
using System.IO;

namespace Enigma.Tasks.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The reference lists the application's own tests import and export.
/// </summary>
public static class TestLists
{
    /// <summary>
    /// Gets the path of the reference list, as the Listes web app exported it.
    /// </summary>
    public static string JudithJsonPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "liste-judith.json");

    /// <summary>
    /// Gets the path of the reference list in its original Markdown shape.
    /// </summary>
    public static string JudithMarkdownPath => Path.Combine(AppContext.BaseDirectory, "Fixtures", "liste-judith.md");

    /// <summary>
    /// Reads the reference list's text exactly as it sits on disk.
    /// </summary>
    /// <returns>The file's text.</returns>
    public static string ReadJudithJson() => File.ReadAllText(JudithJsonPath);
}
