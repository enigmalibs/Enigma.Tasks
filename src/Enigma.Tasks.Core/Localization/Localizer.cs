using System.Text.RegularExpressions;

namespace Enigma.Tasks.Core.Localization;

/// <summary>
/// Chooses between the two languages of every text a user can read.
/// </summary>
/// <remarks>
/// The language belongs to the whole process, not to a thread or a flow: messages are also written on
/// background threads, and they are read in the same window. A text that is computed once and kept stays in
/// the language it was made in, so what shows a text reads it again after a change.
/// </remarks>
public static partial class Localizer
{
    private const char NonBreakingSpace = '\u00A0';

    private static volatile AppLanguage _current = AppLanguage.English;

    /// <summary>
    /// Gets the language texts are read in, which <see cref="LanguageSwitcher"/> changes.
    /// </summary>
    public static AppLanguage Current
    {
        get => _current;
        internal set => _current = value;
    }

    /// <summary>
    /// Gets a text in the current language.
    /// </summary>
    /// <param name="english">The text in English.</param>
    /// <param name="french">
    /// The text in French, with ordinary spaces: those that must not break a line are put in here.
    /// </param>
    /// <returns>The text.</returns>
    public static string Text(string english, string french)
        => _current == AppLanguage.French ? KeepTogether(french) : english;

    /// <summary>
    /// Gets a text that depends on a number, in the current language.
    /// </summary>
    /// <param name="count">The number: English has a plural for everything but 1, French only from 2.</param>
    /// <param name="englishOne">The text in English, singular.</param>
    /// <param name="englishMany">The text in English, plural.</param>
    /// <param name="frenchOne">The text in French, singular.</param>
    /// <param name="frenchMany">The text in French, plural.</param>
    /// <returns>The text.</returns>
    public static string Count(int count, string englishOne, string englishMany, string frenchOne, string frenchMany)
        => Text(count == 1 ? englishOne : englishMany, count < 2 ? frenchOne : frenchMany);

    /// <summary>
    /// French puts a space before these signs and inside its quotation marks; a line that broke there would
    /// start with a lone colon.
    /// </summary>
    private static string KeepTogether(string french)
        => FrenchSpaces().Replace(french, NonBreakingSpace.ToString());

    [GeneratedRegex(" (?=[?!:;»])|(?<=«) ")]
    private static partial Regex FrenchSpaces();
}
