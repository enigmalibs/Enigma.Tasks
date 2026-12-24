using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Storage;
using Enigma.Tasks.Core.Storage.Sql;
using Enigma.Tasks.Core.Storage.Sqlite;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// The file is at the one schema version this application knows; any other is set aside or refused, and
/// never changed.
/// </summary>
public sealed class SqliteDatabaseTests : IDisposable
{
    private readonly TempDatabase _temp = new();

    /// <summary>
    /// Initialises a new instance, with the folder the database goes in.
    /// </summary>
    public SqliteDatabaseTests() => Directory.CreateDirectory(Path.GetDirectoryName(_temp.File)!);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    /// <inheritdoc />
    public void Dispose() => _temp.Dispose();

    [Fact]
    public async Task ANewFile_IsAtTheCurrentVersion_WithItsTables()
    {
        SqliteDatabase database = await StartAsync();

        Assert.Null(database.SetAsidePath);
        Assert.Equal(2L, Scalar(_temp.File, "PRAGMA user_version;"));
        Assert.Equal(
            "categories,items,legacy_imports,list_members,lists,users",
            Scalar(_temp.File, "SELECT group_concat(name, ',') FROM (SELECT name FROM sqlite_schema WHERE type = 'table' ORDER BY name);"));
    }

    /// <summary>
    /// What the Settings page promises about the local file, its folder included.
    /// </summary>
    [Fact]
    public async Task ReadingTheLists_CreatesTheFolderAndTheFile()
    {
        Directory.Delete(Path.GetDirectoryName(_temp.File)!);

        Assert.Empty(await new SqlListRepository(new SqliteDatabase(_temp.File)).GetAllAsync(ListKind.List, Token));

        Assert.Equal(2L, Scalar(_temp.File, "PRAGMA user_version;"));
        Assert.Equal(1L, Scalar(_temp.File, "SELECT COUNT(*) FROM sqlite_schema WHERE name = 'lists';"));
    }

    [Fact]
    public async Task AFileOfAnEarlierVersion_IsSetAside_AndANewOneStarted()
    {
        MakeFile(version: 1, note: "first");

        SqliteDatabase database = await StartAsync();

        string aside = Beside("tasks.v1.db");
        Assert.Equal(aside, database.SetAsidePath);
        Assert.Equal("first", Scalar(aside, "SELECT text FROM notes;"));
        Assert.Equal(1L, Scalar(aside, "PRAGMA user_version;"));
        Assert.Equal(2L, Scalar(_temp.File, "PRAGMA user_version;"));
        Assert.Equal(0L, Scalar(_temp.File, "SELECT COUNT(*) FROM sqlite_schema WHERE name = 'notes';"));
        Assert.Null((await StartAsync()).SetAsidePath);
    }

    [Fact]
    public async Task ASecondFileOfAnEarlierVersion_DoesNotReplaceTheFirst()
    {
        MakeFile(version: 1, note: "first");
        await StartAsync();
        File.Delete(_temp.File);
        MakeFile(version: 1, note: "second");

        SqliteDatabase database = await StartAsync();

        Assert.Equal(Beside("tasks.v1-2.db"), database.SetAsidePath);
        Assert.Equal("first", Scalar(Beside("tasks.v1.db"), "SELECT text FROM notes;"));
        Assert.Equal("second", Scalar(Beside("tasks.v1-2.db"), "SELECT text FROM notes;"));
    }

    [Fact]
    public async Task AFileOfANewerVersion_IsRefused_AndLeftAsItIs()
    {
        MakeFile(version: 3, note: "later");
        byte[] before = await File.ReadAllBytesAsync(_temp.File, Token);

        ListStorageException refusal = await Assert.ThrowsAsync<ListStorageException>(StartAsync);

        Assert.Contains("schema 3; this one reads up to 2", refusal.Message, StringComparison.Ordinal);
        Assert.Equal(before, await File.ReadAllBytesAsync(_temp.File, Token));
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(_temp.File)!));
    }

    private static object? Scalar(string file, string sql)
    {
        using SqliteConnection connection = new($"Data Source={file};Pooling=False");
        connection.Open();
        using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return command.ExecuteScalar();
    }

    private string Beside(string name) => Path.Combine(Path.GetDirectoryName(_temp.File)!, name);

    /// <summary>
    /// Opens the database as a start of the application does.
    /// </summary>
    private async Task<SqliteDatabase> StartAsync()
    {
        SqliteDatabase database = new(_temp.File);
        await new SqlListRepository(database).GetAllAsync(ListKind.List, Token);

        return database;
    }

    private void MakeFile(int version, string note)
        => Scalar(_temp.File, $"CREATE TABLE notes (text TEXT); INSERT INTO notes VALUES ('{note}'); PRAGMA user_version = {version};");
}
