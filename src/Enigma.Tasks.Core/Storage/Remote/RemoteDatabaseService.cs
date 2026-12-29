using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.Settings;
using Enigma.Tasks.Core.Diagnostics;
using Microsoft.Extensions.Logging;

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

    private readonly ISettingsService _settings;
    private readonly ISecretStore _secrets;
    private readonly IRemoteConnectionTester _tester;
    private readonly ILogger<RemoteDatabaseService> _logger;
    private readonly Lock _gate = new();
    private ServerPassword? _session;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="settings">Where the connection is kept.</param>
    /// <param name="secrets">Where its password is kept.</param>
    /// <param name="tester">What tries a connection out.</param>
    /// <param name="logger">Keeps what a message does not say.</param>
    public RemoteDatabaseService(
        ISettingsService settings,
        ISecretStore secrets,
        IRemoteConnectionTester tester,
        ILogger<RemoteDatabaseService> logger)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(secrets);
        ArgumentNullException.ThrowIfNull(tester);
        ArgumentNullException.ThrowIfNull(logger);

        _settings = settings;
        _logger = logger;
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

        (ServerPassword? known, string? unknown) = await ResolveAsync(settings, password, cancellationToken)
            .ConfigureAwait(false);

        if (known is null)
        {
            return new RemoteSaveResult(false, false, unknown);
        }

        ServerPassword bound = ServerPassword.For(settings, known.Password);

        // The secret first: the settings must never claim a password that was not kept. A password already
        // kept is written again when the connection got stricter, so that nothing can go back unnoticed.
        string? notRemembered = string.IsNullOrEmpty(password) && bound.SslMode == known.SslMode
            ? NotRememberedBefore()
            : await RememberAsync(bound, cancellationToken).ConfigureAwait(false);
        bool remembered = notRemembered is null;

        SetSession(bound);

        await _settings
            .UpdateAsync(
                current => current with
                {
                    RemoteDatabase = settings with
                    {
                        ProfileName = settings.ProfileName.Trim(),
                        PasswordSaved = remembered,
                    },
                },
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

        (ServerPassword? known, string? unknown) = await ResolveAsync(settings, password, cancellationToken)
            .ConfigureAwait(false);

        return known is null
            ? new RemoteConnectionResult(RemoteConnectionFailure.PasswordRequired, unknown ?? CoreText.PasswordNeeded)
            : await _tester
                .TestAsync(PostgresConnectionString.Build(settings, known.Password), cancellationToken)
                .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task RemoveAsync(CancellationToken cancellationToken = default)
    {
        // The password first: once the connection is forgotten, nothing is left to try again from.
        try
        {
            await _secrets.DeleteAsync(PasswordSecretName, cancellationToken).ConfigureAwait(false);
        }
        catch (SecretStoreException exception) when (Current is not { PasswordSaved: true })
        {
            _logger.LogInformation(exception, "There was no password to delete, and nowhere to delete it from");

            // No password was kept, often because of the very same problem, such as a keyring that is not
            // installed: that must not make the connection impossible to remove.
        }

        SetSession(null);

        await _settings
            .UpdateAsync(current => current with { RemoteDatabase = null }, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<string?> GetConnectionStringAsync(CancellationToken cancellationToken = default)
    {
        // Checked too: the settings file can be edited by hand.
        if (Current is not { } current || PostgresConnectionString.Check(current) is not null)
        {
            return null;
        }

        (ServerPassword? known, _) = await ResolveAsync(current, null, cancellationToken).ConfigureAwait(false);

        return known is null ? null : PostgresConnectionString.Build(current, known.Password);
    }

    /// <summary>
    /// Finds the password to use for a server.
    /// </summary>
    /// <returns>The password, or <see langword="null"/> and a sentence asking for it.</returns>
    private async Task<(ServerPassword? Known, string? Problem)> ResolveAsync(
        RemoteDatabaseSettings settings,
        string? typed,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(typed))
        {
            return (ServerPassword.For(settings, typed), null);
        }

        if (Current is not { } saved)
        {
            return (null, CoreText.PasswordNeeded);
        }

        ServerPassword? known = GetSession();

        if (known is null)
        {
            if (!saved.PasswordSaved)
            {
                return (null, CoreText.PasswordNeeded);
            }

            known = await ReadStoredAsync(cancellationToken).ConfigureAwait(false);

            if (known is null)
            {
                return (null, CoreText.PasswordUnreadable);
            }
        }

        return known.MayBeSentTo(settings) ? (known, null) : (null, CoreText.PasswordNeeded);
    }

    private async Task<ServerPassword?> ReadStoredAsync(CancellationToken cancellationToken)
    {
        try
        {
            return ServerPassword.Parse(
                await _secrets.ReadAsync(PasswordSecretName, cancellationToken).ConfigureAwait(false));
        }
        catch (SecretStoreException exception)
        {
            _logger.LogFailure(exception, "Reading the kept password");

            // Same outcome as a secret that is gone: the user has to enter it.
            return null;
        }
    }

    /// <summary>
    /// Keeps a password, with the server it is for.
    /// </summary>
    /// <returns><see langword="null"/>, or why it is not remembered.</returns>
    private async Task<string?> RememberAsync(ServerPassword password, CancellationToken cancellationToken)
    {
        if (!_secrets.IsPersistent)
        {
            return CoreText.NowhereSafe;
        }

        try
        {
            await _secrets.WriteAsync(PasswordSecretName, password.Serialize(), cancellationToken).ConfigureAwait(false);

            return null;
        }
        catch (SecretStoreException exception)
        {
            _logger.LogFailure(exception, "Keeping the password");

            return CoreText.PasswordNotSaved(exception.Message);
        }
    }

    private string? NotRememberedBefore()
    {
        if (Current is { PasswordSaved: true })
        {
            return null;
        }

        return _secrets.IsPersistent ? CoreText.PasswordNotKept : CoreText.NowhereSafe;
    }

    private ServerPassword? GetSession()
    {
        lock (_gate)
        {
            return _session;
        }
    }

    private void SetSession(ServerPassword? session)
    {
        lock (_gate)
        {
            _session = session;
        }
    }
}
