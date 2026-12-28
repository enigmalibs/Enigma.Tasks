namespace Enigma.Tasks.Core.Services;

/// <summary>
/// The catalogs the application knows about, and the one being edited — the same contract as the
/// lists' <see cref="IActiveListService"/>, over the catalog store.
/// </summary>
public interface IActiveCatalogService : IActiveListService, IKnownCatalogs;
