using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sqlite;
using Microsoft.Data.Sqlite;

namespace Enigma.Tasks.Core.UnitTests.Infrastructure;

/// <summary>
/// Files that stand for servers: a person is remembered there, as on a remote database, and every statement is
/// written down.
/// </summary>
/// <param name="file">The file that is the first server.</param>
public sealed class TracedServer(string file) : IListDatabase
{
    /// <summary>
    /// Gets or sets the file the next operations go to.
    /// </summary>
    public string File { get; set; } = file;

    /// <inheritdoc />
    public string UserName { get; set; } = "Anna";

    /// <inheritdoc />
    public object? UserScope => (File, UserName);

    /// <summary>
    /// Gets the statements that were run, with the values of their parameters.
    /// </summary>
    public List<string> Statements { get; } = [];

    /// <inheritdoc />
    public Task<T> UseAsync<T>(Func<DbConnection, CancellationToken, Task<T>> work, CancellationToken cancellationToken = default)
        => new SqliteDatabase(File).UseAsync(
            (connection, token) =>
            {
                SQLitePCL.raw.sqlite3_trace(((SqliteConnection)connection).Handle, (_, sql) => Statements.Add(sql), null);

                return work(connection, token);
            },
            cancellationToken);
}
