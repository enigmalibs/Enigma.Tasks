using System.Collections.Generic;
using Enigma.Tasks.Core.Model;

namespace Enigma.Tasks.Core.Backup;

/// <summary>
/// What a backup file holds.
/// </summary>
/// <param name="Lists">The lists, in the file's order.</param>
/// <param name="Catalogs">The catalogs, in the file's order.</param>
public sealed record BackupContent(IReadOnlyList<TaskList> Lists, IReadOnlyList<TaskList> Catalogs);
