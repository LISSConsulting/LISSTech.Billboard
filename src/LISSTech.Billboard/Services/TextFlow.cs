using System;
using System.Text;
using System.Text.RegularExpressions;

namespace LISSTech.Billboard.Services;

/// <summary>
/// Typographic line-break control for the Modern design: no single word left alone on the last
/// line, and numbers stay with their unit.
/// </summary>
internal static class TextFlow
{
    public const char NoBreakSpace = '\u00A0';
    private const int MaxTailWordLength = 12;

    private static readonly Regex NumberUnit = new Regex(
        @"(\d+) (?=(?:minutes?|hours?|days?|AM|PM)\b)",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase | RegexOptions.Compiled);

    /// <summary>Plain single-paragraph text (title, hint, note, footer).</summary>
    public static string Apply(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return text ?? "";

        // Each line is its own paragraph: a hard line break is honoured and never bound across.
        var lines = text.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd('\r');
            lines[i] = BindTail(NumberUnit.Replace(line, "$1" + NoBreakSpace)) + lines[i].Substring(line.Length);
        }
        return string.Join("\n", lines);
    }

    /// <summary>Markdown message: the tail of every paragraph and list item, and number + unit pairs.</summary>
    public static string ApplyMarkdown(string? message)
    {
        if (string.IsNullOrEmpty(message))
            return message ?? "";

        var lines = NumberUnit.Replace(message, "$1" + NoBreakSpace).Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            var trimmed = line.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(trimmed))
                continue;

            var isItem = trimmed.StartsWith("- ", StringComparison.Ordinal);
            var next = i + 1 < lines.Length ? lines[i + 1].TrimEnd('\r') : null;
            var endsParagraph = isItem || next == null || string.IsNullOrWhiteSpace(next) ||
                next.StartsWith("- ", StringComparison.Ordinal);
            if (!endsParagraph)
                continue;

            // Keep the "- " list marker intact: only the item text is bound.
            var prefix = isItem ? "- " : "";
            var bound = BindTail(trimmed.Substring(prefix.Length));
            lines[i] = prefix + bound + line.Substring(trimmed.Length);
        }
        return string.Join("\n", lines);
    }

    /// <summary>Joins the last two words with a no-break space when the last word is short.</summary>
    public static string BindTail(string text)
    {
        var end = text.Length;
        while (end > 0 && char.IsWhiteSpace(text[end - 1]))
            end--;
        if (end == 0)
            return text;

        var space = text.LastIndexOf(' ', end - 1);
        if (space <= 0 || char.IsWhiteSpace(text[space - 1]))
            return text;

        var last = text.Substring(space + 1, end - space - 1);
        if (WordLength(last) > MaxTailWordLength)
            return text;

        var sb = new StringBuilder(text);
        sb[space] = NoBreakSpace;
        return sb.ToString();
    }

    // Markdown emphasis markers do not count towards the word length.
    private static int WordLength(string word)
    {
        var count = 0;
        foreach (var c in word)
        {
            if (c != '*' && c != '_' && c != '`')
                count++;
        }
        return count;
    }
}
