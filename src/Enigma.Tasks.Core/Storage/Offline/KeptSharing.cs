using System.Collections.Generic;
using System.Text.Json;

namespace Enigma.Tasks.Core.Storage.Offline;

/// <summary>
/// Who has a list, as the <see cref="ServerCopy"/> writes it.
/// </summary>
/// <param name="IsOwner">Whether it is one's own.</param>
/// <param name="Owner">The name of its owner.</param>
/// <param name="Members">The names of the others.</param>
internal sealed record KeptSharing(bool IsOwner, string Owner, IReadOnlyList<string> Members)
{
    /// <summary>
    /// Writes who has a list.
    /// </summary>
    /// <param name="sharing">Who has it.</param>
    /// <returns>The text.</returns>
    public static string Write(ListSharing sharing)
        => JsonSerializer.Serialize(
            new KeptSharing(sharing.IsOwner, sharing.OwnerName, sharing.Members),
            ServerCopyJsonContext.Default.KeptSharing);

    /// <summary>
    /// Reads who has a list back.
    /// </summary>
    /// <param name="text">What <see cref="Write"/> returned.</param>
    /// <returns>Who has it.</returns>
    public static ListSharing Read(string text)
    {
        KeptSharing kept = JsonSerializer.Deserialize(text, ServerCopyJsonContext.Default.KeptSharing)!;

        return new ListSharing(kept.IsOwner, kept.Owner, kept.Members);
    }
}
