using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Resources;

namespace Enigma.Tasks.Core.Storage.Sql;

// Who a list is shared with, and the people there are.
public sealed partial class SqlListRepository
{
    /// <inheritdoc />
    public Task<ShareResult> ShareAsync(string id, string userName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(userName);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                if (!await OwnsAsync(connection, transaction, id, user, token).ConfigureAwait(false))
                {
                    return new ShareResult(ShareOutcome.NotOwner, null);
                }

                object? member = await ScalarAsync(
                    connection,
                    transaction,
                    "SELECT id FROM users WHERE name_key = @key;",
                    token,
                    ("@key", Profiles.Key(userName))).ConfigureAwait(false);

                if (member is not string memberId)
                {
                    return new ShareResult(ShareOutcome.UnknownUser, null);
                }

                if (memberId == user)
                {
                    return new ShareResult(ShareOutcome.Self, null);
                }

                int added = await ExecuteAsync(
                    connection,
                    transaction,
                    "INSERT INTO list_members (list_id, user_id) VALUES (@id, @member) ON CONFLICT (list_id, user_id) DO NOTHING;",
                    token,
                    ("@id", id),
                    ("@member", memberId)).ConfigureAwait(false);

                return new ShareResult(
                    added > 0 ? ShareOutcome.Shared : ShareOutcome.AlreadyShared,
                    await ReadOwnSharingAsync(connection, transaction, id, user, token).ConfigureAwait(false));
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> StopSharingAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        return InTransactionAsync(
            IsolationLevel.Unspecified,
            async (connection, transaction, user, token) =>
            {
                await ExecuteAsync(
                    connection,
                    transaction,
                    """
                    DELETE FROM list_members
                    WHERE list_id = @id AND EXISTS (SELECT 1 FROM lists WHERE lists.id = @id AND lists.owner_id = @user);
                    """,
                    token,
                    ("@id", id),
                    ("@user", user)).ConfigureAwait(false);

                return await OwnsAsync(connection, transaction, id, user, token).ConfigureAwait(false);
            },
            cancellationToken);
    }

    /// <summary>
    /// Finds a person by name inside a transaction the caller owns, adding them the first time.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="name">Their name.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <returns>Their identity.</returns>
    /// <exception cref="ListStorageException">The name cannot be used.</exception>
    internal static async Task<string> EnsureUserAsync(
        DbConnection connection,
        DbTransaction transaction,
        string name,
        CancellationToken cancellationToken)
    {
        if (Profiles.Check(name) is { } problem)
        {
            throw new ListStorageException(problem);
        }

        string key = Profiles.Key(name);

        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO users (id, name, name_key) VALUES (@id, @name, @key) ON CONFLICT (name_key) DO NOTHING;",
            cancellationToken,
            ("@id", Guid.CreateVersion7().ToString()),
            ("@name", name.Trim()),
            ("@key", key)).ConfigureAwait(false);

        return await ReadUserAsync(
            connection,
            transaction,
            "SELECT id FROM users WHERE name_key = @key;",
            cancellationToken,
            ("@key", key)).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads who has a list of the caller's own.
    /// </summary>
    private static async Task<ListSharing> ReadOwnSharingAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        string user,
        CancellationToken cancellationToken)
    {
        string owner = await ReadUserAsync(
            connection,
            transaction,
            "SELECT name FROM users WHERE id = @user;",
            cancellationToken,
            ("@user", user)).ConfigureAwait(false);

        List<string> members = [];
        await QueryAsync(
            connection,
            transaction,
            "SELECT u.name FROM list_members m JOIN users u ON u.id = m.user_id WHERE m.list_id = @id ORDER BY u.name_key;",
            row => members.Add(row.GetString(0)),
            cancellationToken,
            ("@id", id)).ConfigureAwait(false);

        return new ListSharing(true, owner, members);
    }

    /// <summary>
    /// Reads something about a person who is registered.
    /// </summary>
    /// <exception cref="ListStorageException">They are not, or not any more.</exception>
    private static async Task<string> ReadUserAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
        => await ScalarAsync(connection, transaction, sql, cancellationToken, parameters).ConfigureAwait(false) as string
            ?? throw new ListStorageException(CoreText.UserGone);

    private static Task<bool> OwnsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string id,
        string user,
        CancellationToken cancellationToken)
        => ExistsAsync(
            connection,
            transaction,
            "SELECT COUNT(*) FROM lists WHERE id = @id AND owner_id = @user;",
            cancellationToken,
            ("@id", id),
            ("@user", user));
}
