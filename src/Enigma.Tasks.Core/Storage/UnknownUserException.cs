using Enigma.Tasks.Core.Resources;

namespace Enigma.Tasks.Core.Storage;

/// <summary>
/// The database does not know the person an operation is done for, or not any more.
/// </summary>
internal sealed class UnknownUserException : ListStorageException
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    public UnknownUserException()
        : base(CoreText.UserGone)
    {
    }
}
