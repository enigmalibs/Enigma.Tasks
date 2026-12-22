using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// A list as the repository holds it.
/// </summary>
/// <param name="Id">Its identity: the only thing about it that never changes.</param>
/// <param name="List">What is in it.</param>
public sealed record StoredList(string Id, TaskList List);
