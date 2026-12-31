using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Tasks.Core.Localization;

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
    /// Dark rather than System by default, for the desktop: its control library defines a Dark and a Light
    /// dictionary only, so on a desktop whose platform theme cannot be resolved, "follow the
    /// system" would leave the window with no colours at all.
    /// </remarks>
    public ThemePreference Theme { get; init; } = ThemePreference.Dark;

    /// <summary>
    /// Gets the language the application speaks: English until the user says otherwise, whatever the
    /// system's is.
    /// </summary>
    public AppLanguage Language { get; init; } = AppLanguage.English;

    /// <summary>
    /// Gets the folder version 1 kept its list files in. Only read, to import them.
    /// </summary>
    public string? WorkspacePath { get; init; }

    /// <summary>
    /// Gets the file name version 1 remembered the open list by, until that file is imported and
    /// <see cref="LastListId"/> takes over.
    /// </summary>
    public string? LastListFile { get; init; }

    /// <summary>
    /// Gets the identity of the list that was open when the application last closed, if one was.
    /// </summary>
    public string? LastListId { get; init; }

    /// <summary>
    /// Gets a value indicating whether the checklist page shows its structural controls.
    /// </summary>
    public bool EditMode { get; init; }

    /// <summary>
    /// Gets the folded categories, keyed by the list's identity.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> CollapsedCategories { get; init; }
        = new Dictionary<string, IReadOnlyList<string>>();

    /// <summary>
    /// Gets the order the user put their lists and catalogs in, by identity. Those it does not name come
    /// after, by name.
    /// </summary>
    /// <remarks>
    /// One sequence for both kinds, and for both databases: an identity is only ever used once, and only
    /// what is shown together is compared.
    /// </remarks>
    public IReadOnlyList<string> ListOrder { get; init; } = [];

    /// <summary>
    /// Gets which database the lists are in.
    /// </summary>
    public DatabaseKind Database { get; init; } = DatabaseKind.Local;

    /// <summary>
    /// Gets the connection to the remote database; <see langword="null"/> when none is set up.
    /// </summary>
    public RemoteDatabaseSettings? RemoteDatabase { get; init; }

    /// <summary>
    /// Returns these settings with one list's folded categories replaced.
    /// </summary>
    /// <param name="listId">The list's identity.</param>
    /// <param name="categoryIds">The categories that are folded.</param>
    /// <returns>The new settings.</returns>
    public AppSettings WithCollapsed(string listId, IReadOnlyList<string> categoryIds)
    {
        Dictionary<string, IReadOnlyList<string>> collapsed = new(CollapsedCategories);

        if (categoryIds.Count == 0)
        {
            collapsed.Remove(listId);
        }
        else
        {
            collapsed[listId] = categoryIds;
        }

        return this with { CollapsedCategories = collapsed };
    }

    /// <summary>
    /// Gets the folded categories of one list.
    /// </summary>
    /// <param name="listId">The list's identity.</param>
    /// <returns>The folded category identifiers, empty when none are.</returns>
    public IReadOnlyList<string> CollapsedIn(string listId)
        => CollapsedCategories.TryGetValue(listId, out IReadOnlyList<string>? ids) ? ids : [];

    /// <summary>
    /// Returns these settings with some lists, or some catalogs, in another order.
    /// </summary>
    /// <param name="ids">Their identities, in the order they should be shown.</param>
    /// <returns>
    /// The new settings. What <paramref name="ids"/> does not name keeps its order: the other kind, and what
    /// is in the other database.
    /// </returns>
    public AppSettings WithListOrder(IReadOnlyCollection<string> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);

        return this with { ListOrder = [.. ids.Union(ListOrder)] };
    }
}
