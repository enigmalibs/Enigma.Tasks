using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Tasks.Core.Security;

namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// Keeps secrets in the Linux desktop's keyring (GNOME Keyring, KWallet) through <c>secret-tool</c>.
/// </summary>
/// <remarks>
/// The command rather than libsecret itself: a mistake in calling a program is an error message, where
/// one in calling a native library is a crash. The secret only ever travels on the standard streams,
/// never as an argument, which every user of the machine could read.
/// </remarks>
public sealed class SecretToolSecretStore : ISecretStore
{
    private const string Command = "secret-tool";

    private readonly ICommandRunner _runner;
    private readonly TimeSpan _timeLimit;

    /// <summary>
    /// Initialises a new instance.
    /// </summary>
    /// <param name="runner">What runs the command.</param>
    public SecretToolSecretStore(ICommandRunner runner)
        : this(runner, TimeSpan.FromSeconds(60))
    {
    }

    /// <summary>
    /// Initialises a new instance with a time limit of its own.
    /// </summary>
    /// <param name="runner">What runs the command.</param>
    /// <param name="timeLimit">
    /// How long one call may take. A locked keyring shows its own unlock prompt, so a call can last as
    /// long as somebody needs to type a password.
    /// </param>
    internal SecretToolSecretStore(ICommandRunner runner, TimeSpan timeLimit)
    {
        ArgumentNullException.ThrowIfNull(runner);

        _runner = runner;
        _timeLimit = timeLimit;
    }

    /// <inheritdoc />
    public bool IsPersistent => true;

    /// <inheritdoc />
    public async Task<string?> ReadAsync(string name, CancellationToken cancellationToken = default)
    {
        SecretName.ThrowIfInvalid(name);

        CommandResult result = await RunAsync(["lookup", .. Attributes(name)], null, cancellationToken);

        if (result is { ExitCode: 1 } && string.IsNullOrWhiteSpace(result.StandardError))
        {
            return null;
        }

        ThrowIfFailed(result);

        return result.StandardOutput.EndsWith('\n') ? result.StandardOutput[..^1] : result.StandardOutput;
    }

    /// <inheritdoc />
    public async Task WriteAsync(string name, string secret, CancellationToken cancellationToken = default)
    {
        SecretName.ThrowIfInvalid(name);
        ArgumentNullException.ThrowIfNull(secret);

        ThrowIfFailed(await RunAsync(
            ["store", $"--label=Enigma.Tasks: {name}", .. Attributes(name)],
            secret,
            cancellationToken));
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string name, CancellationToken cancellationToken = default)
    {
        SecretName.ThrowIfInvalid(name);

        ThrowIfFailed(await RunAsync(["clear", .. Attributes(name)], null, cancellationToken));
    }

    private static string[] Attributes(string name) => ["service", "enigma-tasks", "secret", name];

    private static void ThrowIfFailed(CommandResult result)
    {
        if (result.ExitCode != 0)
        {
            string firstLine = result.StandardError.Trim().Split('\n')[0].Trim();

            throw new SecretStoreException(
                firstLine.Length > 0 ? firstLine : $"{Command} failed with exit code {result.ExitCode}.");
        }
    }

    private async Task<CommandResult> RunAsync(
        IReadOnlyList<string> arguments,
        string? standardInput,
        CancellationToken cancellationToken)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(_timeLimit);

        try
        {
            return await _runner.RunAsync(Command, arguments, standardInput, limit.Token);
        }
        catch (Win32Exception exception)
        {
            throw new SecretStoreException(
                "secret-tool is not installed (package libsecret, or libsecret-tools on Debian and Ubuntu).",
                exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SecretStoreException("The keyring did not answer.", exception);
        }
    }
}
