namespace Enigma.Tasks.Core.Model;

/// <summary>
/// What was taken out of a list, and where from — everything needed to put it back.
/// </summary>
/// <remarks>
/// Deleting is the one destructive gesture of a touch-friendly checklist, so every removal
/// hands back one of these and the application keeps the last one for its undo command.
/// </remarks>
public abstract record ListRemoval
{
    private protected ListRemoval()
    {
    }

    /// <summary>
    /// Gets the label of whatever was removed, for the message that announces it.
    /// </summary>
    public abstract string Label { get; }
}
