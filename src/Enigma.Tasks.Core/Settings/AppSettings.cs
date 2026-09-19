using System.Collections.Generic;

namespace Enigma.Tasks.Core.Settings;

/// <summary>
/// Everything the application remembers between runs.
/// </summary>
/// <remarks>
/// Immutable: a change is a new instance produced with <c>with</c>, which is what lets the
/// settings service hand the same snapshot to every reader without any of them being able to
/// change it behind the others' backs.
/// </remarks>
public sealed record AppSettings
{
    /// <summary>
    /// Gets the theme to paint in.
    /// </summary>
    /// <remarks>
    /// Dark rather than System by default: the control library defines a Dark and a Light
    /// dictionary only, so on a desktop whose platform theme cannot be resolved, "follow the
    /// system" would leave the window with no colours at all.
    /// </remarks>
    public ThemePreference Theme { get; init; } = ThemePreference.Dark;

    /// <summary>
    /// Gets the folder the lists live in.
    /// </summary>
    public string WorkspacePath { get; init; } = string.Empty;

    /// <summary>
    /// Gets the file name of the list that was open when the application last closed.
    /// </summary>
    public string? LastListFile { get; init; }

    /// <summary>
    /// Gets a value indicating whether the checklist page shows its structural controls.
    /// </summary>
    public bool EditMode { get; init; }

    /// <summary>
    /// Gets the folded categories, keyed by the list's file name.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> CollapsedCategories { get; init; }
        = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// Returns these settings with one list's folded categories replaced.
    /// </summary>
    /// <param name="listFile">The list's file name.</param>
    /// <param name="categoryIds">The categories that are folded.</param>
    /// <returns>The new settings.</returns>
    public AppSettings WithCollapsed(string listFile, IReadOnlyList<string> categoryIds)
    {
        Dictionary<string, IReadOnlyList<string>> collapsed = new(CollapsedCategories);

        if (categoryIds.Count == 0)
        {
            collapsed.Remove(listFile);
        }
        else
        {
            collapsed[listFile] = categoryIds;
        }

        return this with { CollapsedCategories = collapsed };
    }

    /// <summary>
    /// Gets the folded categories of one list.
    /// </summary>
    /// <param name="listFile">The list's file name.</param>
    /// <returns>The folded category identifiers, empty when none are.</returns>
    public IReadOnlyList<string> CollapsedIn(string listFile)
        => CollapsedCategories.TryGetValue(listFile, out IReadOnlyList<string>? ids) ? ids : [];
}
