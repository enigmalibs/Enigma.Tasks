using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Threading;
using Android.Security.Keystore;
using Enigma.Tasks.Core.Security;
using Enigma.Tasks.Mobile.Resources;
using Java.Security;
using Javax.Crypto;
using Javax.Crypto.Spec;
using CipherMode = Javax.Crypto.CipherMode;

namespace Enigma.Tasks.Android;

/// <summary>
/// Encrypts with an AES-256-GCM key that lives in the Android Keystore and never leaves it.
/// </summary>
/// <remarks>
/// A blob is the cipher's 12-byte initialisation vector followed by the encrypted secret and its tag.
/// The file is left out of Android's backups (<c>Resources/xml</c>). One that reached another phone all the
/// same could not be opened there, since the key stays here: the password would be asked for again.
/// </remarks>
public sealed class AndroidKeystoreProtector : ISecretProtector
{
    private const string Provider = "AndroidKeyStore";
    private const string Alias = "enigma-tasks-secrets";
    private const string Transformation = "AES/GCM/NoPadding";
    private const int IvLength = 12;
    private const int TagBits = 128;

    private readonly Lock _gate = new();

    /// <inheritdoc />
    public byte[] Protect(byte[] secret)
    {
        ArgumentNullException.ThrowIfNull(secret);

        try
        {
            using Cipher cipher = GetCipher();
            cipher.Init(CipherMode.EncryptMode, GetOrCreateKey());

            byte[]? iv = cipher.GetIV();
            byte[]? encrypted = cipher.DoFinal(secret);

            return iv is { Length: IvLength } && encrypted is not null
                ? [.. iv, .. encrypted]
                : throw new CryptographicException(Strings.KeystoreEncryptedNothing);
        }
        catch (Java.Lang.Exception exception)
        {
            throw Refused(exception);
        }
    }

    /// <inheritdoc />
    public byte[]? Unprotect(byte[] blob)
    {
        ArgumentNullException.ThrowIfNull(blob);

        if (blob.Length <= IvLength)
        {
            return null;
        }

        try
        {
            if (FindKey() is not { } key)
            {
                return null;
            }

            using Cipher cipher = GetCipher();
            using GCMParameterSpec parameters = new(TagBits, blob[..IvLength]);
            cipher.Init(CipherMode.DecryptMode, key, parameters);

            return cipher.DoFinal(blob[IvLength..]);
        }
        catch (GeneralSecurityException)
        {
            // Damaged, or encrypted with a key this phone does not have.
            return null;
        }
        catch (Java.Lang.Exception exception)
        {
            throw Refused(exception);
        }
    }

    private static Cipher GetCipher()
        => Cipher.GetInstance(Transformation) ?? throw new CryptographicException(Strings.KeystoreNoCipher);

    private static CryptographicException Refused(Java.Lang.Exception exception)
        => new(string.Format(CultureInfo.CurrentCulture, Strings.KeystoreRefused, exception.Message), exception);

    private static IKey? FindKey()
    {
        KeyStore store = KeyStore.GetInstance(Provider) ?? throw new CryptographicException(Strings.KeystoreMissing);
        store.Load(null);

        return store.GetKey(Alias, null);
    }

    private IKey GetOrCreateKey()
    {
        // Two first uses at once would each make a key, and the second would orphan what the first encrypted.
        lock (_gate)
        {
            return FindKey() ?? CreateKey();
        }
    }

    private static IKey CreateKey()
    {
        // No user authentication: the application reads its own secret without a prompt.
        KeyGenParameterSpec parameters = new KeyGenParameterSpec.Builder(Alias, KeyStorePurpose.Encrypt | KeyStorePurpose.Decrypt)
            .SetBlockModes(KeyProperties.BlockModeGcm)
            .SetEncryptionPaddings(KeyProperties.EncryptionPaddingNone)
            .SetKeySize(256)
            .Build();

        KeyGenerator generator = KeyGenerator.GetInstance(KeyProperties.KeyAlgorithmAes, Provider)
            ?? throw new CryptographicException(Strings.KeystoreNoKeyGenerator);
        generator.Init(parameters);

        return generator.GenerateKey() ?? throw new CryptographicException(Strings.KeystoreNoKey);
    }
}
