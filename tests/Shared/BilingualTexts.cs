using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Enigma.Tasks.Core.Localization;

namespace Enigma.Tasks.Tests.Shared;

/// <summary>
/// Reads every text of a class in both languages, and looks for what a translation gets wrong without the
/// compiler noticing.
/// </summary>
/// <remarks>
/// Changes the language of the process: to be called from a collection that runs beside no other.
/// </remarks>
internal static partial class BilingualTexts
{
    /// <summary>
    /// Checks a class of texts: its properties, and its methods with what they are given.
    /// </summary>
    /// <param name="texts">The class.</param>
    /// <param name="same">The members that are the same in both languages on purpose.</param>
    /// <returns>One line per problem, naming the member.</returns>
    public static IReadOnlyList<string> Check(Type texts, params string[] same) => Check(texts, [], same);

    /// <summary>
    /// Checks a class of texts whose methods take more than texts and numbers.
    /// </summary>
    /// <param name="texts">The class.</param>
    /// <param name="samples">What to give the parameters of any other type.</param>
    /// <param name="same">The members that are the same in both languages on purpose.</param>
    /// <returns>One line per problem, naming the member.</returns>
    public static IReadOnlyList<string> Check(Type texts, IReadOnlyList<object> samples, params string[] same)
    {
        List<string> problems = [];
        HashSet<string> identical = [];
        AppLanguage before = Localizer.Current;

        try
        {
            foreach (FieldInfo field in texts.GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => !same.Contains(field.Name)))
            {
                problems.Add($"{field.Name}: a constant has one language only.");
            }

            foreach ((string name, Func<string> read, IReadOnlyList<string> given) in Read(texts, samples))
            {
                new LanguageSwitcher().Use(AppLanguage.English);
                string english = read();
                new LanguageSwitcher().Use(AppLanguage.French);
                string french = read();

                if (string.IsNullOrWhiteSpace(english) || string.IsNullOrWhiteSpace(french))
                {
                    problems.Add($"{name}: empty in one language.");
                }

                if (english == french && !same.Contains(name) && identical.Add(name))
                {
                    problems.Add($"{name}: the same in both languages: {english}");
                }

                if (!Holes(english, given).SetEquals(Holes(french, given)))
                {
                    problems.Add($"{name}: not the same values in: {english} / {french}");
                }

                if (LoneSigns().IsMatch(french) || french.Contains('\''))
                {
                    problems.Add($"{name}: French spaces or apostrophe: {french}");
                }
            }
        }
        finally
        {
            new LanguageSwitcher().Use(before);
        }

        return problems;
    }

    private static IEnumerable<(string Name, Func<string> Read, IReadOnlyList<string> Given)> Read(Type texts, IReadOnlyList<object> samples)
    {
        foreach (PropertyInfo property in texts.GetProperties(BindingFlags.Public | BindingFlags.Static).Where(property => property.PropertyType == typeof(string)))
        {
            yield return (property.Name, () => (string)property.GetValue(null)!, []);
        }

        foreach (MethodInfo method in texts.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => !method.IsSpecialName && method.ReturnType == typeof(string)))
        {
            foreach (object?[] arguments in Arguments(method.GetParameters(), samples))
            {
                yield return (
                    method.Name,
                    () => (string)method.Invoke(null, arguments)!,
                    [.. arguments.Where(argument => argument is string or int).Select(argument => Convert.ToString(argument, CultureInfo.InvariantCulture)!)]);
            }
        }
    }

    /// <summary>
    /// Every combination of a few values per parameter: 0, 1 and more for a number, which decide on a plural.
    /// </summary>
    private static IEnumerable<object?[]> Arguments(ParameterInfo[] parameters, IReadOnlyList<object> samples)
    {
        IEnumerable<object?[]> combinations = [[]];

        foreach (ParameterInfo parameter in parameters)
        {
            object?[] values = parameter.ParameterType switch
            {
                Type type when type == typeof(string) => [$"<{parameter.Name}>"],
                Type type when type == typeof(int) => [0, 1, 7 + (10 * parameter.Position)],
                Type type when type == typeof(bool) => [false, true],
                Type type when type.IsEnum => [.. Enum.GetValues(type).Cast<object>()],
                Type type when type == typeof(IReadOnlyList<string>) => [new[] { "<Anna>", "<Bob>" }],
                Type type when samples.Where(type.IsInstanceOfType).ToArray() is { Length: > 0 } fitting => fitting,
                Type type => throw new NotSupportedException($"{parameter.Member.Name}: no sample of {type}."),
            };

            combinations = [.. combinations.SelectMany(combination => values.Select(value => (object?[])[.. combination, value]))];
        }

        return combinations;
    }

    /// <summary>
    /// What was put in a text, and the holes still to be filled. 0 and 1 may be said in words.
    /// </summary>
    private static HashSet<string> Holes(string text, IReadOnlyList<string> given)
        => [.. given.Where(value => value is not ("0" or "1") && text.Contains(value, StringComparison.Ordinal)), .. Placeholders().Matches(text).Select(match => match.Value)];

    [GeneratedRegex(@"\{\d[^}]*\}")]
    private static partial Regex Placeholders();

    [GeneratedRegex(@" [?!:;»]|« ")]
    private static partial Regex LoneSigns();
}
