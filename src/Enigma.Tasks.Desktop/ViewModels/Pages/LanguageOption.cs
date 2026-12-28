using Enigma.Tasks.Core.Localization;

namespace Enigma.Tasks.Desktop.ViewModels.Pages;

/// <summary>
/// A language and what to call it.
/// </summary>
/// <param name="Label">What the user reads.</param>
/// <param name="Value">The setting it stands for.</param>
public sealed record LanguageOption(string Label, AppLanguage Value);
