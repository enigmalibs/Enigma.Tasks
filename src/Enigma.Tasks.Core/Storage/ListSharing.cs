using System.Collections.Generic;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// Who has a list, as seen by the person it was read for.
/// </summary>
/// <param name="IsOwner">Whether the list is that person's own.</param>
/// <param name="OwnerName">The name of the person it belongs to.</param>
/// <param name="Members">The names of the people it is shared with, its owner aside, in order.</param>
public sealed record ListSharing(bool IsOwner, string OwnerName, IReadOnlyList<string> Members)
{
    /// <summary>
    /// Gets what a list starts with: one's own, shared with nobody.
    /// </summary>
    public static ListSharing Private { get; } = new(true, "", []);

    /// <summary>
    /// Gets a value indicating whether anybody but the owner has the list.
    /// </summary>
    public bool IsShared => Members.Count > 0;
}
