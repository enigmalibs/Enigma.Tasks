using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Core.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Tasks.Core.UnitTests;

/// <summary>
/// Secrets in encrypted files.
/// </summary>
public sealed class FileSecretStoreTests : IDisposable
{
    private const string Name = "a-secret";
    private const string Secret = "pässwörd;'\"=é";

    private readonly TempWorkspace _workspace = new();
    private readonly ReversingProtector _protector = new();

    private string FilePath => Path.Combine(_workspace.Location.SecretsPath, Name + ".bin");

    /// <inheritdoc />
    public void Dispose() => _workspace.Dispose();

    [Fact]
    public void SecretsPath_IsBesideTheSettings()
        => Assert.Equal(Path.Combine(_workspace.Installation, "secrets"), _workspace.Location.SecretsPath);

    [Fact]
    public async Task ASecret_IsReadBackByANewInstanceAndIsNotInTheFileInClear()
    {
        await Open().WriteAsync(Name, "first", TestContext.Current.CancellationToken);
        await Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken);

        Assert.Equal(Secret, await Open().ReadAsync(Name, TestContext.Current.CancellationToken));

        byte[] file = await File.ReadAllBytesAsync(FilePath, TestContext.Current.CancellationToken);
        Assert.Equal(-1, file.AsSpan().IndexOf(Encoding.UTF8.GetBytes(Secret)));
        Assert.Equal([FilePath], Directory.GetFiles(_workspace.Location.SecretsPath));
    }

    [Fact]
    public async Task TheFile_IsTheOwnersAlone()
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix file modes only.");
            return;
        }

        await Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(FilePath));
        Assert.Equal(
            UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(_workspace.Location.SecretsPath));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheFile_IsTheOwnersBeforeAnythingIsInIt(bool oneIsLeft)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix file modes only.");
            return;
        }

        string path = Path.Combine(_workspace.Installation, "a-file.tmp");

        if (oneIsLeft)
        {
            File.WriteAllText(path, "of a write that was interrupted");
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        }

        using FileStream file = FileSecretStore.CreateForOwner(path);

        Assert.Equal(0, file.Length);
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
    }

    [Fact]
    public async Task ABlobThatCannotBeOpened_ReadsAsAbsent()
    {
        await Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken);
        _protector.HasLostItsKey = true;

        Assert.Null(await Open().ReadAsync(Name, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ADeletedSecret_IsGoneAndDeletingItAgainIsNotAnError()
    {
        FileSecretStore store = Open();
        await store.DeleteAsync(Name, TestContext.Current.CancellationToken);
        await store.WriteAsync(Name, Secret, TestContext.Current.CancellationToken);

        await store.DeleteAsync(Name, TestContext.Current.CancellationToken);
        await store.DeleteAsync(Name, TestContext.Current.CancellationToken);

        Assert.Null(await store.ReadAsync(Name, TestContext.Current.CancellationToken));
    }

    [Theory]
    [InlineData("../x")]
    [InlineData("A")]
    [InlineData("")]
    [InlineData("a\n")]
    public async Task ANameThatIsNotASimpleOne_IsRefused(string name)
        => await Assert.ThrowsAsync<ArgumentException>(
            () => Open().ReadAsync(name, TestContext.Current.CancellationToken));

    [Fact]
    public async Task AFolderThatCannotBeCreated_IsASecretStoreException()
    {
        await File.WriteAllTextAsync(_workspace.Location.SecretsPath, "in the way", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<SecretStoreException>(
            () => Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheBytesInClear_AreWipedAfterAWriteAndAfterARead()
    {
        await Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken);
        AssertWiped(1);

        Assert.Equal(Secret, await Open().ReadAsync(Name, TestContext.Current.CancellationToken));
        AssertWiped(2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task TheBytesInClear_AreWipedAfterAFailedWrite(bool refusedByTheSystem)
    {
        _protector.Refuses = refusedByTheSystem;
        await File.WriteAllTextAsync(_workspace.Location.SecretsPath, "in the way", TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<SecretStoreException>(
            () => Open().WriteAsync(Name, Secret, TestContext.Current.CancellationToken));

        AssertWiped(1);
    }

    private void AssertWiped(int arrays)
    {
        Assert.Equal(arrays, _protector.InClear.Count);
        Assert.All(_protector.InClear, array =>
        {
            Assert.Equal(Encoding.UTF8.GetByteCount(Secret), array.Length);
            Assert.All(array, value => Assert.Equal(0, value), throwIfEmpty: true);
        }, throwIfEmpty: true);
    }

    private FileSecretStore Open() => new(_workspace.Location.SecretsPath, _protector);
}
