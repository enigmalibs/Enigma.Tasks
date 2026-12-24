using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Serialization;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Asks the user for a path.
/// </summary>
/// <remarks>
/// A seam of this application's own over the control library's pickers. The library's convenient
/// string-path overloads are extension methods, which a test cannot stand in for; this interface
/// is what lets the import and export logic be exercised without a window.
/// </remarks>
public interface IFilePicker
{
    /// <summary>
    /// Asks for a list file to read.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chosen path, or <see langword="null"/> when the user cancelled.</returns>
    Task<string?> PickListToOpenAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks where to write a list.
    /// </summary>
    /// <param name="suggestedFileName">The file name to offer, extension included.</param>
    /// <param name="format">Which format is being written.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chosen path, or <see langword="null"/> when the user cancelled.</returns>
    Task<string?> PickDestinationAsync(
        string suggestedFileName,
        ListFormat format,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks where to write a backup.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chosen path, or <see langword="null"/> when the user cancelled.</returns>
    Task<string?> PickBackupDestinationAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks for a backup to read.
    /// </summary>
    /// <param name="cancellationToken">Cancels the request.</param>
    /// <returns>The chosen path, or <see langword="null"/> when the user cancelled.</returns>
    Task<string?> PickBackupToOpenAsync(CancellationToken cancellationToken = default);
}
