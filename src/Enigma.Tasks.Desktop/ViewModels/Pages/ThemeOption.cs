using Enigma.Tasks.Core.Settings;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// One theme the application can be painted in, with the word the user reads for it.
/// </summary>
/// <param name="Label">What it is called.</param>
/// <param name="Value">What it means.</param>
public sealed record ThemeOption(string Label, ThemePreference Value);
