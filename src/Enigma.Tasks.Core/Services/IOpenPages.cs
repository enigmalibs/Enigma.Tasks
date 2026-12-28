using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Services;

/// <summary>
/// The pages an application left open on something of the database in use, if it has such pages.
/// </summary>
public interface IOpenPages
{
    /// <summary>
    /// Leaves them, as another database takes the place of the one they show.
    /// </summary>
    /// <returns>A task that completes once they are gone.</returns>
    Task LeaveAsync();
}
