using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// The <see cref="ICommandRunner"/> over real processes.
/// </summary>
/// <remarks>
/// A program given by its name alone is looked for here, in the absolute folders of <c>PATH</c>, and started
/// by its full path. .NET would look beside the application and in the working directory first, so a program
/// of that name in a downloaded or shared folder would run, and be handed the password.
/// </remarks>
public sealed class ProcessCommandRunner : ICommandRunner
{
    /// <summary>
    /// UTF-8 with no byte-order mark: one would become part of what the program reads.
    /// </summary>
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private const int FileNotFound = 2;
    private const UnixFileMode AnyExecute =
        UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute;

    /// <inheritdoc />
    public async Task<CommandResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string? standardInput,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        string program = Path.IsPathFullyQualified(fileName)
            ? fileName
            : FindProgram(fileName, Environment.GetEnvironmentVariable("PATH")) ?? throw new Win32Exception(FileNotFound);

        using Process process = new()
        {
            StartInfo = new ProcessStartInfo(program, arguments)
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = Utf8NoBom,
                StandardOutputEncoding = Utf8NoBom,
                StandardErrorEncoding = Utf8NoBom,
                UseShellExecute = false,
                CreateNoWindow = true,
            },
        };

        process.Start();

        try
        {
            // Both outputs are read from the start: a program that fills one nobody reads never ends.
            Task<string> output = process.StandardOutput.ReadToEndAsync(cancellationToken);
            Task<string> error = process.StandardError.ReadToEndAsync(cancellationToken);

            await WriteInputAsync(process, standardInput, cancellationToken);
            await process.WaitForExitAsync(cancellationToken);

            return new CommandResult(process.ExitCode, await output, await error);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);

            throw;
        }
    }

    /// <summary>
    /// Finds a program in the folders of <c>PATH</c>.
    /// </summary>
    /// <param name="name">The program's file name.</param>
    /// <param name="searchPath">
    /// What <c>PATH</c> holds. An empty or a relative entry means a place under the working directory, and is
    /// skipped.
    /// </param>
    /// <returns>Its full path, or <see langword="null"/> when no folder holds an executable of that name.</returns>
    internal static string? FindProgram(string name, string? searchPath)
        => (searchPath ?? string.Empty)
            .Split(Path.PathSeparator)
            .Where(Path.IsPathFullyQualified)
            .Select(folder => Path.Combine(folder, name))
            .FirstOrDefault(IsExecutable);

    private static bool IsExecutable(string path)
        => File.Exists(path) && (OperatingSystem.IsWindows() || (File.GetUnixFileMode(path) & AnyExecute) != 0);

    private static async Task WriteInputAsync(Process process, string? text, CancellationToken cancellationToken)
    {
        try
        {
            if (text is not null)
            {
                await process.StandardInput.WriteAsync(text.AsMemory(), cancellationToken);
            }

            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // The program ended without reading its input; its exit code says why.
        }
    }
}
