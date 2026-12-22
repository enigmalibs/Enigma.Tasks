using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// Runs a command-line program to its end.
/// </summary>
public interface ICommandRunner
{
    /// <summary>
    /// Runs a program and waits for it.
    /// </summary>
    /// <param name="fileName">
    /// The program: its full path, or its name alone, which is looked for in the absolute folders of <c>PATH</c>.
    /// </param>
    /// <param name="arguments">Its arguments, visible to every user of the machine: never a secret.</param>
    /// <param name="standardInput">What it reads on its standard input, if anything.</param>
    /// <param name="cancellationToken">Ends the program.</param>
    /// <returns>What it answered.</returns>
    /// <exception cref="System.ComponentModel.Win32Exception">The program could not be started.</exception>
    Task<CommandResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string? standardInput,
        CancellationToken cancellationToken = default);
}
