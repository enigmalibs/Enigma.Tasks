namespace Enigma.Tasks.Desktop.Services.Secrets;

/// <summary>
/// What a command-line program answered.
/// </summary>
/// <param name="ExitCode">Its exit code.</param>
/// <param name="StandardOutput">What it wrote on its standard output.</param>
/// <param name="StandardError">What it wrote on its standard error.</param>
public sealed record CommandResult(int ExitCode, string StandardOutput, string StandardError);
