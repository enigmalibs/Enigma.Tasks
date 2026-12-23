namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The answer to a request to share a list.
/// </summary>
/// <param name="Outcome">What became of it.</param>
/// <param name="Sharing">
/// Who has the list after a <see cref="ShareOutcome.Shared"/> or an
/// <see cref="ShareOutcome.AlreadyShared"/>; otherwise <see langword="null"/>.
/// </param>
public sealed record ShareResult(ShareOutcome Outcome, ListSharing? Sharing);
