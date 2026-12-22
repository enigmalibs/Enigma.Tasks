using System.Collections.Generic;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// What a pasted connection string says.
/// </summary>
/// <param name="Settings">The connection, without its password.</param>
/// <param name="Password">The password, when the string held one.</param>
/// <param name="Ignored">The names of the parameters that were not carried over.</param>
public sealed record PostgresConnectionImport(
    RemoteDatabaseSettings Settings,
    string? Password,
    IReadOnlyList<string> Ignored)
{
    /// <summary>
    /// Describes the import without its password, which a generated description would print.
    /// </summary>
    /// <returns>The connection's settings.</returns>
    public override string ToString() => Settings.ToString();
}
