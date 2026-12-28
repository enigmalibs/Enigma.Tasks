using System;
using System.Data.Common;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Core.Storage.Sql;

// Running one statement.
public sealed partial class SqlListRepository
{
    /// <summary>
    /// Runs one statement inside a transaction the caller owns.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="sql">The statement.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <returns>How many rows it changed.</returns>
    internal static async Task<int> ExecuteAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            return await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Asks a <c>COUNT(*)</c> whether it counts anything. The engines count in different integer types.
    /// </summary>
    private static async Task<bool> ExistsAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
        => Convert.ToInt64(
            await ScalarAsync(connection, transaction, sql, cancellationToken, parameters).ConfigureAwait(false),
            CultureInfo.InvariantCulture) > 0;

    private static async Task<object?> ScalarAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            return await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Runs one query inside a transaction the caller owns.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The open transaction.</param>
    /// <param name="sql">The query.</param>
    /// <param name="onRow">What to do with each row.</param>
    /// <param name="cancellationToken">Cancels it.</param>
    /// <param name="parameters">Its parameters.</param>
    /// <returns>A task that completes once every row was read.</returns>
    internal static async Task QueryAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        Action<DbDataReader> onRow,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = Command(connection, transaction, sql, parameters);

        await using (command.ConfigureAwait(false))
        {
            DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);

            await using (reader.ConfigureAwait(false))
            {
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    onRow(reader);
                }
            }
        }
    }

    private static DbCommand Command(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        DbCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        foreach ((string name, object value) in parameters)
        {
            DbParameter parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        return command;
    }
}
