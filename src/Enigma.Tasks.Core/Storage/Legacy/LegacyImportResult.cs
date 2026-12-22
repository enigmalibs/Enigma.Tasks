using System.Collections.Generic;
using Enigma.Tasks.Core.Workspace;

namespace Enigma.Tasks.Core.Storage.Legacy;

/// <summary>
/// Where importing an earlier version's files stands.
/// </summary>
/// <param name="Imported">
/// The identity each file's list was given, by file name — what a setting that named the file needs to
/// be pointed at. Every file ever imported from the folder, not only this time's: a crash between the
/// import and the change to the settings must not lose the connection.
/// </param>
/// <param name="Problems">The files that could not be read this time, left where they are.</param>
/// <param name="IsFinished">
/// Whether the folder will not be looked at again. <see langword="false"/> when it is missing or
/// something in it could not be opened.
/// </param>
public sealed record LegacyImportResult(
    IReadOnlyDictionary<string, string> Imported,
    IReadOnlyList<WorkspaceProblem> Problems,
    bool IsFinished);
