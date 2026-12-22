namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// A file of an earlier version that could not be brought into the database.
/// </summary>
/// <param name="Path">The file, or the folder when it is the folder that is out of reach.</param>
/// <param name="Message">Why, ready to show.</param>
/// <remarks>
/// It is reported and left exactly where it is. It is the user's data: a bug in this application must
/// never be the reason it is gone.
/// </remarks>
public sealed record WorkspaceProblem(string Path, string Message);
