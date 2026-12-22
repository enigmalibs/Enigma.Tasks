namespace Enigma.Tasks.Core.Serialization;

/// <summary>
/// The two text formats a list can be read from and written to.
/// </summary>
public enum ListFormat
{
    /// <summary>
    /// The application's own format — what a saved list is, and the one that survives a round
    /// trip untouched.
    /// </summary>
    Json,

    /// <summary>
    /// The Markdown shape these lists were originally typed in: <c># Title</c>,
    /// <c>## Category</c>, <c>- [ ] item</c>. It carries no identifiers.
    /// </summary>
    Markdown,
}
