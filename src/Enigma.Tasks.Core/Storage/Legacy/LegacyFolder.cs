namespace Enigma.Tasks.Core.Storage.Legacy;

/// <summary>
/// A folder an earlier version kept its JSON files in.
/// </summary>
/// <param name="Path">The folder; it need not exist.</param>
/// <param name="Kind">What its files are.</param>
public sealed record LegacyFolder(string Path, ListKind Kind);
