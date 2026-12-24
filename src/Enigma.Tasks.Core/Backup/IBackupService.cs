using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Serialization;
using Enigma.Tasks.Core.Storage;

namespace Enigma.Tasks.Core.Backup;

/// <summary>
/// Writes everything the database in use holds to one file, and adds such a file to the database in use.
/// </summary>
/// <remarks>
/// Adding never replaces nor deletes anything: importing the same file twice gives everything twice. A
/// change that is still waiting to be saved is not in the database yet: flush before exporting.
/// </remarks>
public interface IBackupService
{
    /// <summary>
    /// Writes every list and catalog the current person sees to a file, replacing what was there.
    /// </summary>
    /// <param name="destinationPath">The file.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns>How much was written.</returns>
    Task<BackupSummary> ExportAsync(string destinationPath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes every list and catalog the current person sees to a stream, which stays open.
    /// </summary>
    /// <param name="destination">The stream.</param>
    /// <param name="cancellationToken">Cancels the export.</param>
    /// <returns>How much was written.</returns>
    Task<BackupSummary> ExportAsync(Stream destination, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds every list and catalog of a backup file; they belong to the current person.
    /// </summary>
    /// <param name="sourcePath">The file.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>How much was added.</returns>
    /// <exception cref="ListValidationException">
    /// The file is not a backup this application can read; nothing was added.
    /// </exception>
    /// <exception cref="ListStorageException">The database failed; what was added before that stays.</exception>
    Task<BackupSummary> ImportAsync(string sourcePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds every list and catalog of a backup read from a stream; they belong to the current person.
    /// </summary>
    /// <param name="source">The stream.</param>
    /// <param name="cancellationToken">Cancels the import.</param>
    /// <returns>How much was added.</returns>
    /// <exception cref="ListValidationException">
    /// The stream is not a backup this application can read; nothing was added.
    /// </exception>
    /// <exception cref="ListStorageException">The database failed; what was added before that stays.</exception>
    Task<BackupSummary> ImportAsync(Stream source, CancellationToken cancellationToken = default);
}
