namespace Enigma.Tasks.Core.Services;

/// <summary>
/// Tells the user that something went wrong while nobody was waiting for it.
/// </summary>
/// <remarks>
/// Called on any thread: whoever shows the message marshals onto the thread of its user interface.
/// </remarks>
public interface IFailureReporter
{
    /// <summary>
    /// Shows a message.
    /// </summary>
    /// <param name="message">What went wrong, in the user's language.</param>
    void Report(string message);
}
