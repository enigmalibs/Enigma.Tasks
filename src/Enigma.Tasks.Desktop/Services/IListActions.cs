using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// Everything that adds, copies, renames, removes or exports a list — with the notification that
/// says what happened.
/// </summary>
/// <remarks>
/// One place for these rather than a copy in every ViewModel: the library page, the window's
/// file drop and the keyboard shortcuts all do the same things, and they all have to keep
/// <see cref="IActiveListService"/> and the database in step.
/// </remarks>
public interface IListActions : IEntryActions, INewListActions
{
    /// <summary>
    /// Writes what is pending and reads everything again from the database.
    /// </summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>
    /// <see langword="false"/> when it could not be read, which was said; what is on screen is then left alone.
    /// </returns>
    Task<bool> RefreshAsync(CancellationToken cancellationToken = default);
}
