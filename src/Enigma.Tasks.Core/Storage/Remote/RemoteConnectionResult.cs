namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// How a connection test went.
/// </summary>
/// <param name="Failure">Why it failed, or <see cref="RemoteConnectionFailure.None"/>.</param>
/// <param name="Message">The outcome, ready to show.</param>
public sealed record RemoteConnectionResult(RemoteConnectionFailure Failure, string Message)
{
    /// <summary>
    /// Gets a value indicating whether the server accepted the connection.
    /// </summary>
    public bool Succeeded => Failure == RemoteConnectionFailure.None;
}
