using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Core.Storage.Remote;

/// <summary>
/// The <see cref="IRemoteDatabaseService"/> over the settings file and the system's protected storage.
/// </summary>
public sealed class RemoteDatabaseService : IRemoteDatabaseService
{
    /// <summary>
    /// The name the password is kept under in the <see cref="ISecretStore"/>.
    /// </summary>
    public const string PasswordSecretName = "remote-database-password";

    private const string EnterPassword = "Enter the password for this server.";
    private const string AskedAgain = "It will be asked again after a restart.";

    private readonly ISettingsService _settings;
    private readonly ISecretStore _secrets;
    private readonly IRemoteConnectionTester _tester;
    private readonly Lock _gate = new();
    private SessionPassword? _session;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Where the connection is kept.</param>
    /// <param name="secrets">Where its password is kept.</param>
    /// <param name="tester">What tries a connection out.</param>
    public RemoteDatabaseService(ISettingsService settings, ISecretStore secrets, IRemoteConnectionTester tester)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(tester);

        _settings = settings;
        _secrets = secrets;
        _tester = tester;
    }

    /// <inheritdoc />
    public RemoteDatabaseSettings? Current => _settings.Current.RemoteDatabase;

    /// <inheritdoc />
    public bool RemembersPasswords => _secrets.IsPersistent;

    /// <inheritdoc />
    public async Task<RemoteSaveResult> SaveAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default)
    {
        if (PostgresConnectionString.Check(settings) is { } invalid)
        {
            return new RemoteSaveResult(false, false, invalid);
        }

        (string? resolved, string? unresolved) = await ResolveAsync(settings, password, cancellationToken)
            .ConfigureAwait(false);

        if (resolved is null)
        {
            return new RemoteSaveResult(false, false, unresolved);
        }

        // The secret first: the settings must never claim a password that was not kept.
        string? notRemembered = string.IsNullOrEmpty(password)
            ? NotRememberedBefore()
            : await RememberAsync(password, cancellationToken).ConfigureAwait(false);
        bool remembered = notRemembered is null;

        SetSession(new SessionPassword(settings, resolved));

        await _settings
            .UpdateAsync(
                current => current with { RemoteDatabase = settings with { PasswordSaved = remembered } },
                cancellationToken)
            .ConfigureAwait(false);

        return new RemoteSaveResult(true, remembered, notRemembered);
    }

    /// <inheritdoc />
    public async Task<RemoteConnectionResult> TestAsync(
        RemoteDatabaseSettings settings,
        string? password,
        CancellationToken cancellationToken = default)
    {
        if (PostgresConnectionString.Check(settings) is { } invalid)
        {
            return new RemoteConnectionResult(RemoteConnectionFailure.InvalidSettings, invalid);
        }

        (string? resolved, string? unresolved) = await ResolveAsync(settings, password, cancellationToken)
            .ConfigureAwait(false);

        return resolved is null
            ? new RemoteConnectionResult(RemoteConnectionFailure.PasswordRequired, unresolved ?? EnterPassword)
            : await _tester
                .TestAsync(PostgresConnectionString.Build(settings, resolved), cancellationToken)
                .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(CancellationToken cancellationToken = default)
    {
        await _settings
            .UpdateAsync(current => current with { RemoteDatabase = null }, cancellationToken)
            .ConfigureAwait(false);

        SetSession(null);

        await _secrets.DeleteAsync(PasswordSecretName, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<string?> GetConnectionStringAsync(CancellationToken cancellationToken = default)
    {
        // Checked too: the settings file can be edited by hand.
        if (Current is not { } current || PostgresConnectionString.Check(current) is not null)
        {
            return null;
        }

        (string? password, _) = await ResolveAsync(current, null, cancellationToken).ConfigureAwait(false);

        return password is null ? null : PostgresConnectionString.Build(current, password);
    }

    private static bool IsSameServer(RemoteDatabaseSettings left, RemoteDatabaseSettings right)
        => string.Equals(left.Host, right.Host, StringComparison.OrdinalIgnoreCase) &&
            left.Port == right.Port &&
            string.Equals(left.Username, right.Username, StringComparison.Ordinal);

    /// <summary>
    /// Finds the password to use for a server.
    /// </summary>
    /// <returns>The password, or <see langword="null"/> and a sentence asking for it.</returns>
    private async Task<(string? Password, string? Problem)> ResolveAsync(
        RemoteDatabaseSettings settings,
        string? typed,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(typed))
        {
            return (typed, null);
        }

        if (Current is not { } saved || !IsSameServer(saved, settings))
        {
            return (null, EnterPassword);
        }

        if (GetSession() is { } session && IsSameServer(session.Server, settings))
        {
            return (session.Password, null);
        }

        if (!saved.PasswordSaved)
        {
            return (null, EnterPassword);
        }

        string? stored = null;

        try
        {
            stored = await _secrets.ReadAsync(PasswordSecretName, cancellationToken).ConfigureAwait(false);
        }
        catch (SecretStoreException)
        {
            // Same outcome as a secret that is gone: the user has to enter it.
        }

        return string.IsNullOrEmpty(stored)
            ? (null, "The saved password could not be read back. Enter it again.")
            : (stored, null);
    }

    /// <summary>
    /// Keeps a typed password.
    /// </summary>
    /// <returns><see langword="null"/>, or why it is not remembered.</returns>
    private async Task<string?> RememberAsync(string password, CancellationToken cancellationToken)
    {
        if (!_secrets.IsPersistent)
        {
            return NowhereSafe();
        }

        try
        {
            await _secrets.WriteAsync(PasswordSecretName, password, cancellationToken).ConfigureAwait(false);

            return null;
        }
        catch (SecretStoreException exception)
        {
            return $"The password could not be kept: {exception.Message} {AskedAgain}";
        }
    }

    private string? NotRememberedBefore()
    {
        if (Current is { PasswordSaved: true })
        {
            return null;
        }

        return _secrets.IsPersistent ? $"The password is not kept. {AskedAgain}" : NowhereSafe();
    }

    private static string NowhereSafe() => $"This system has nowhere safe to keep the password. {AskedAgain}";

    private SessionPassword? GetSession()
    {
        lock (_gate)
        {
            return _session;
        }
    }

    private void SetSession(SessionPassword? session)
    {
        lock (_gate)
        {
            _session = session;
        }
    }

    /// <summary>
    /// The password of this run, with the server it was entered for.
    /// </summary>
    private sealed class SessionPassword(RemoteDatabaseSettings server, string password)
    {
        public RemoteDatabaseSettings Server { get; } = server;

        public string Password { get; } = password;
    }
}
