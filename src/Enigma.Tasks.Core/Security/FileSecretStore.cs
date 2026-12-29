using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Diagnostics;
using Enigma.Tasks.Core.Resources;

namespace Enigma.Tasks.Core.Security;

/// <summary>
/// Keeps each secret in a file of its own, encrypted by the system.
/// </summary>
/// <remarks>
/// The files are useless without the key, which is why they may lie in the application's data folder. The
/// arrays a secret passes through in clear are wiped here, once for every <see cref="ISecretProtector"/>; the
/// strings it arrives and leaves as cannot be.
/// </remarks>
public sealed class FileSecretStore : ISecretStore
{
    private const UnixFileMode OwnerFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode OwnerFolder = OwnerFile | UnixFileMode.UserExecute;

    private readonly string _folder;
    private readonly ISecretProtector _protector;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="folder">The folder to keep the files in; created when first needed.</param>
    /// <param name="protector">What encrypts them.</param>
    public FileSecretStore(string folder, ISecretProtector protector)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);
        ArgumentNullException.ThrowIfNull(protector);

        _folder = folder;
        _protector = protector;
    }

    /// <inheritdoc />
    public bool IsPersistent => true;

    /// <inheritdoc />
    public Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
    {
        string path = PathOf(name);

        return RunAsync(
            () =>
            {
                if (!File.Exists(path) || _protector.Unprotect(File.ReadAllBytes(path)) is not { } clear)
                {
                    return null;
                }

                try
                {
                    return Encoding.UTF8.GetString(clear);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(clear);
                }
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task WriteAsync(string name, string secret, CancellationToken cancellationToken = default)
    {
        string path = PathOf(name);
        ArgumentNullException.ThrowIfNull(secret);

        return RunAsync(
            () =>
            {
                byte[] blob = Protect(secret);
                string temporary = path + ".tmp";

                if (OperatingSystem.IsWindows())
                {
                    Directory.CreateDirectory(_folder);
                }
                else
                {
                    Directory.CreateDirectory(_folder, OwnerFolder);
                }

                using (FileStream stream = CreateForOwner(temporary))
                {
                    stream.Write(blob);
                }

                File.Move(temporary, path, overwrite: true);

                return true;
            },
            cancellationToken);
    }

    /// <inheritdoc />
    public Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        string path = PathOf(name);

        return RunAsync(
            () =>
            {
                // File.Delete accepts a missing file, but not a missing folder.
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return true;
            },
            cancellationToken);
    }

    /// <summary>
    /// Creates a file that is its owner's alone from the start, before there is anything in it.
    /// </summary>
    /// <param name="path">The file; what an interrupted write has left there is removed.</param>
    /// <returns>The file, open and empty.</returns>
    internal static FileStream CreateForOwner(string path)
    {
        // A file that is there already would keep the mode it has.
        File.Delete(path);

        FileStreamOptions options = new() { Mode = FileMode.CreateNew, Access = FileAccess.Write };

        // On Windows the file has the access rules of its folder, which is in the user's profile.
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = OwnerFile;
        }

        return new FileStream(path, options);
    }

    private byte[] Protect(string secret)
    {
        byte[] clear = Encoding.UTF8.GetBytes(secret);

        try
        {
            return _protector.Protect(clear);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(clear);
        }
    }

    private static async Task<T> RunAsync<T>(Func<T> work, CancellationToken cancellationToken)
    {
        try
        {
            return await Task.Run(work, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is CryptographicException || exception.IsExpected)
        {
            throw new SecretStoreException(
                exception is CryptographicException ? CoreText.NotEncrypted : exception.Explanation,
                exception);
        }
    }

    private string PathOf(string name)
    {
        SecretName.ThrowIfInvalid(name);

        return Path.Combine(_folder, name + ".bin");
    }
}
