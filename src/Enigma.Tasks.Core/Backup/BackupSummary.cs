namespace Enigma.Tasks.Core.Backup;

/// <summary>
/// How much a backup wrote or added.
/// </summary>
/// <param name="Lists">How many lists.</param>
/// <param name="Catalogs">How many catalogs.</param>
public sealed record BackupSummary(int Lists, int Catalogs);
