namespace Enigma.Tasks.Core.Workspace;

/// <summary>
/// The catalogs: collections of categories and items, with nothing ticked, that lists are built from.
/// </summary>
/// <remarks>
/// <para>
/// The same contract as the lists' <see cref="IWorkspaceStore"/>, and never the same content. A catalog
/// is an ordinary list whose items are all unticked, so an exported catalog imports as a list, and any
/// list file imports as a catalog.
/// </para>
/// <para>
/// Every list that comes in — imported, duplicated or added — is unticked on the way in. A save stores
/// the catalog as it is.
/// </para>
/// </remarks>
public interface ICatalogStore : IWorkspaceStore;
