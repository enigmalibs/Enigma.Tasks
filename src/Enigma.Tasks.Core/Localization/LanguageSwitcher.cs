namespace Enigma.Tasks.Core.Localization;

/// <summary>
/// Changes the language every text is read in.
/// </summary>
/// <remarks>
/// Texts are read from everywhere, so <see cref="Localizer"/> is static; the language is changed from here only,
/// which no other assembly can get around.
/// </remarks>
public sealed class LanguageSwitcher
{
    /// <summary>
    /// Reads every text in a language from now on.
    /// </summary>
    /// <param name="language">The language.</param>
    /// <returns><see langword="true"/> when it was another one until now.</returns>
    public bool Use(AppLanguage language)
    {
        bool changed = Localizer.Current != language;
        Localizer.Current = language;

        return changed;
    }
}
