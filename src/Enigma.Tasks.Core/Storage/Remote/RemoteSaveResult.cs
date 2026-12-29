namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// How saving a connection went.
/// </summary>
/// <param name="Saved">Whether the connection was saved.</param>
/// <param name="PasswordRemembered">Whether its password survives a restart.</param>
/// <param name="Message">
/// Ready to show: the problem when nothing was saved, or why the password is not remembered;
/// otherwise <see langword="null"/>.
/// </param>
public sealed record RemoteSaveResult(bool Saved, bool PasswordRemembered, string? Message)
{
    /// <summary>
    /// Gets why the lists could not be read again through the saved connection, ready to show; otherwise
    /// <see langword="null"/>, also when this connection is not the one in use.
    /// </summary>
    public string? Unread { get; init; }
}
