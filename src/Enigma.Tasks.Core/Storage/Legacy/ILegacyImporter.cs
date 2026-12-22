using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Storage.Legacy;

/// <summary>
/// Brings the JSON files of earlier versions into the database, once.
/// </summary>
public interface ILegacyImporter
{
    /// <summary>
    /// Imports every list file of a folder that has not been imported yet.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="cancellationToken">Cancels the import; what is already in stays in.</param>
    /// <returns>What has been imported so far, and what could not be read.</returns>
    /// <exception cref="ListStorageException">The database failed.</exception>
    /// <remarks>
    /// The files are read and never written, moved or deleted: they are the user's data, and their only
    /// backup until the user decides otherwise.
    /// </remarks>
    Task<LegacyImportResult> ImportAsync(LegacyFolder folder, CancellationToken cancellationToken = default);
}
