using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The script that creates the PostgreSQL database says the same as the schema SQLite really has. It is
/// compared as text: no PostgreSQL server is needed here.
/// </summary>
public sealed partial class PostgresCreationScriptTests : IDisposable
{
    /// <summary>
    /// What this machine has imported from earlier versions' files: of no interest to another one.
    /// </summary>
    private const string LocalOnlyTable = "legacy_imports";

    /// <summary>
    /// What stands in for SQLite's <c>user_version</c>.
    /// </summary>
    private const string VersionTable = "schema_version";

    private readonly TempDatabase _database = new();
    private readonly string _script = File.ReadAllText(
        Path.Combine(AppContext.BaseDirectory, "Fixtures", "create-database.sql"));

    /// <inheritdoc />
    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task TheTablesAndTheirColumns_AreThoseOfTheLocalDatabase()
    {
        await using SqliteConnection connection = await OpenLocalAsync();

        string[] local =
        [
            .. Query(
                connection,
                """
                SELECT t.name || '.' || c.name || CASE WHEN c.pk > 0 THEN ' key ' || c.pk ELSE '' END
                FROM sqlite_schema t JOIN pragma_table_info(t.name) c
                WHERE t.type = 'table'
                """)
                .Where(column => !column.StartsWith(LocalOnlyTable + ".", StringComparison.Ordinal))
                .Order(StringComparer.Ordinal),
        ];

        Assert.Contains("items.list_id key 1", local);
        Assert.Contains("lists.owner_id", local);
        Assert.Contains("lists.version", local);
        Assert.Contains("list_members.user_id key 2", local);
        Assert.Equal(local, ScriptColumns().Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task TheVersion_IsThatOfTheLocalDatabase()
    {
        await using SqliteConnection connection = await OpenLocalAsync();

        Match inserted = InsertedVersion().Match(_script);

        Assert.True(inserted.Success);
        Assert.Equal(Assert.Single(Query(connection, "PRAGMA user_version;")), inserted.Groups["version"].Value);
    }

    [Fact]
    public void EveryTable_IsClosedToOtherRoles()
    {
        string[] tables = [.. CreatedTable().Matches(_script).Select(table => table.Groups["name"].Value)];

        Assert.Contains(VersionTable, tables);
        Assert.Equal(tables, ClosedTable().Matches(_script).Select(table => table.Groups["name"].Value));
    }

    [GeneratedRegex(@"^CREATE TABLE (?<name>\w+) \(\r?\n(?<body>.*?)^\);", RegexOptions.Multiline | RegexOptions.Singleline)]
    private static partial Regex CreatedTable();

    [GeneratedRegex(@"^ALTER TABLE (?<name>\w+)\s+ENABLE ROW LEVEL SECURITY;", RegexOptions.Multiline)]
    private static partial Regex ClosedTable();

    [GeneratedRegex(@"^\s+(?<name>[a-z_]+)\s+(text|integer|boolean)\b(?<key>.*\bPRIMARY KEY\b)?", RegexOptions.Multiline)]
    private static partial Regex Column();

    [GeneratedRegex(@"^\s+PRIMARY KEY \((?<columns>[^)]+)\)", RegexOptions.Multiline)]
    private static partial Regex TableKey();

    [GeneratedRegex(@"^INSERT INTO schema_version \(version\) VALUES \((?<version>\d+)\);", RegexOptions.Multiline)]
    private static partial Regex InsertedVersion();

    private static List<string> Query(SqliteConnection connection, string sql)
    {
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        using SqliteDataReader reader = command.ExecuteReader();

        List<string> rows = [];

        while (reader.Read())
        {
            rows.Add(Convert.ToString(reader.GetValue(0), CultureInfo.InvariantCulture)!);
        }

        return rows;
    }

    /// <summary>
    /// Reads the script's columns as <c>table.column</c>, followed by their place in the primary key.
    /// </summary>
    private IEnumerable<string> ScriptColumns()
    {
        foreach (Match table in CreatedTable().Matches(_script))
        {
            string name = table.Groups["name"].Value;
            string body = table.Groups["body"].Value;

            if (name == VersionTable)
            {
                continue;
            }

            string[] key = TableKey().Match(body) is { Success: true } declared
                ? declared.Groups["columns"].Value.Split(", ")
                : [.. Column().Matches(body).Where(column => column.Groups["key"].Success).Select(column => column.Groups["name"].Value)];

            foreach (string column in Column().Matches(body).Select(column => column.Groups["name"].Value))
            {
                int place = Array.IndexOf(key, column) + 1;

                yield return $"{name}.{column}" + (place > 0 ? $" key {place}" : "");
            }
        }
    }

    /// <summary>
    /// Opens the local database once the application has created it.
    /// </summary>
    private async Task<SqliteConnection> OpenLocalAsync()
    {
        await _database.Repository.GetAllAsync(ListKind.List, TestContext.Current.CancellationToken);

        SqliteConnection connection = new($"Data Source={_database.File};Pooling=False;Mode=ReadOnly");
        await connection.OpenAsync(TestContext.Current.CancellationToken);

        return connection;
    }
}
