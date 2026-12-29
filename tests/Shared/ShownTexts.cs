using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using Enigma.Tasks.Core.Localization;

namespace Enigma.Tasks.Tests.Shared;

/// <summary>
/// Looks at a screen in French for what is still in English, and for what does not fit.
/// </summary>
internal static partial class ShownTexts
{
    /// <summary>
    /// Gets every text a person sees or a screen reader says, menus that are closed included.
    /// </summary>
    /// <param name="root">Where to look.</param>
    /// <returns>The texts.</returns>
    public static IReadOnlyList<string> In(Visual root)
    {
        ArgumentNullException.ThrowIfNull(root);

        List<string?> texts = [];

        foreach (Control control in Visible(root))
        {
            texts.Add(AutomationProperties.GetName(control));
            texts.Add(ToolTip.GetTip(control) as string);
            texts.Add((control as TextBlock)?.Text);
            texts.Add((control as TextBox)?.PlaceholderText);
            texts.AddRange(Headers((control as Button)?.Flyout as MenuFlyout));
            texts.AddRange(Headers(control.ContextFlyout as MenuFlyout));
        }

        return [.. texts.Where(text => !string.IsNullOrWhiteSpace(text)).Select(text => text!).Distinct()];
    }

    /// <summary>
    /// Gets the shown texts that are the English of a class of texts.
    /// </summary>
    /// <param name="shown">What is shown.</param>
    /// <param name="texts">The class.</param>
    /// <returns>What was not translated; empty when all is well.</returns>
    public static IReadOnlyList<string> LeftInEnglish(IEnumerable<string> shown, Type texts)
    {
        ArgumentNullException.ThrowIfNull(shown);
        ArgumentNullException.ThrowIfNull(texts);

        AppLanguage before = Localizer.Current;
        List<string> english = [];

        try
        {
            foreach (PropertyInfo property in texts.GetProperties(BindingFlags.Public | BindingFlags.Static).Where(property => property.PropertyType == typeof(string)))
            {
                new LanguageSwitcher().Use(AppLanguage.English);
                string text = (string)property.GetValue(null)!;
                new LanguageSwitcher().Use(AppLanguage.French);

                if (text != (string)property.GetValue(null)!)
                {
                    english.Add("^" + Hole().Replace(Regex.Escape(text), ".+") + "$");
                }
            }
        }
        finally
        {
            new LanguageSwitcher().Use(before);
        }

        return [.. shown.Where(text => english.Any(pattern => Regex.IsMatch(text, pattern, RegexOptions.Singleline)))];
    }

    /// <summary>
    /// Gets the texts and the buttons that are cut off, or that end beside the window.
    /// </summary>
    /// <param name="root">Where to look.</param>
    /// <param name="window">What they have to fit in.</param>
    /// <returns>What does not fit; empty when all is well.</returns>
    public static IReadOnlyList<string> TooWide(Visual root, Window window)
    {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(window);

        List<string> problems = [];

        foreach (Control control in Visible(root).Where(control => control is TextBlock { Text.Length: > 0 } or Button))
        {
            string name = (control as TextBlock)?.Text ?? AutomationProperties.GetName(control) ?? control.ToString()!;
            Rect bounds = control.TransformToVisual(window) is { } matrix ? new Rect(control.Bounds.Size).TransformToAABB(matrix) : default;

            // One pixel, for what the layout rounds.
            if (bounds.Left < -1 || bounds.Right > window.ClientSize.Width + 1)
            {
                problems.Add($"{name}: from {bounds.Left} to {bounds.Right}");
            }

            if (control is TextBlock text && text.TextLayout.TextLines.Any(line => IsCut(line, text)))
            {
                problems.Add($"{name}: cut at {text.Bounds.Width}");
            }
        }

        return problems;
    }

    private static bool IsCut(TextLine line, TextBlock text)
        => line.HasCollapsed || line.Width > text.Bounds.Width - text.Padding.Left - text.Padding.Right + 1;

    private static IEnumerable<Control> Visible(Visual root)
        => root.GetVisualDescendants().Prepend(root).OfType<Control>().Where(control => control.IsEffectivelyVisible);

    private static IEnumerable<string?> Headers(MenuFlyout? menu)
        => menu?.Items.OfType<MenuItem>().Select(item => item.Header as string) ?? [];

    // As Regex.Escape writes {0}.
    [GeneratedRegex(@"\\\{\d\}")]
    private static partial Regex Hole();
}
