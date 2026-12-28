using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// One list of the <see cref="ServerCopy"/>: as it is here, and as the server last had it.
/// </summary>
/// <param name="Id">Its identity, the same on both sides.</param>
/// <param name="Kind">Which kind it is.</param>
/// <param name="List">What is in it here.</param>
/// <param name="Version">Its version here, which is not the server's.</param>
/// <param name="Sharing">Who has it, as the server last said.</param>
/// <param name="ServerList">
/// What the server had, or <see langword="null"/> when it is not known to have the list.
/// </param>
/// <param name="ServerVersion">The version the server had it at, 0 when it is not known to have it.</param>
/// <param name="IsDeleted">Whether it was deleted here.</param>
internal sealed record CopiedList(
    string Id,
    ListKind Kind,
    TaskList List,
    int Version,
    ListSharing Sharing,
    TaskList? ServerList,
    int ServerVersion,
    bool IsDeleted)
{
    /// <summary>
    /// Gets a value indicating whether the server has yet to be told something about the list.
    /// </summary>
    public bool IsPending => IsDeleted || ServerList is null || !List.HasSameContentAs(ServerList);
}
