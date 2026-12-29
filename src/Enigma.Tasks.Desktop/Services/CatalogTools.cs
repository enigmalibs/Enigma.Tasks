using Enigma.Tasks.Core.Services;

namespace Enigma.Tasks.Desktop.Services;

/// <summary>
/// The <see cref="ListTools"/> of the catalogs.
/// </summary>
public sealed class CatalogTools : ListTools
{
    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="catalogs">Which catalogs there are, and which one is open.</param>
    /// <param name="actions">What can be done to a whole catalog.</param>
    /// <param name="editor">Changes the open catalog.</param>
    public CatalogTools(IActiveCatalogService catalogs, ICatalogActions actions, ICatalogEditor editor)
        : base(catalogs, actions, editor)
    {
    }
}
