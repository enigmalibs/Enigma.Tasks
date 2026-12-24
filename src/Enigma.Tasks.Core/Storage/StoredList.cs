using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// A list as the repository holds it.
/// </summary>
/// <param name="Id">Its identity: the only thing about it that never changes.</param>
/// <param name="List">What is in it.</param>
/// <param name="Version">How many times it has been stored; a save names the version it was made from.</param>
/// <param name="Sharing">Who has it, as seen by the person it was read for.</param>
public sealed record StoredList(string Id, TaskList List, int Version, ListSharing Sharing);
