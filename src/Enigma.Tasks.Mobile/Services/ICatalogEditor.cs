namespace Enigma.Tasks.Mobile.Services;

/// <summary>
/// Every edit of the open catalog — the same contract as the lists' <see cref="IListEditor"/>,
/// Undo of the last deletion included.
/// </summary>
public interface ICatalogEditor : IListEditor;
