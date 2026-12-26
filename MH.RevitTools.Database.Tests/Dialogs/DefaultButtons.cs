using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace MH.RevitTools.Database.Tests.Dialogs;

/// <summary>
/// Reads C# source for Revit TaskDialogs whose default button is set before the dialog has that button: Revit throws
/// "Corresponding button not found. Parameter name: defaultButton" then, as soon as the line runs.
/// </summary>
internal static class DefaultButtons
{
    private static readonly Regex Made = new(@"new\s+(?:[\w.]*TaskDialog|RevitDialog)\s*\(");
    private static readonly Regex InInitializer = new(@"(?<![\w.])DefaultButton\s*=\s*TaskDialogResult\.(\w+)");
    private static readonly Regex InStatement = new(@"(\w+)\.DefaultButton\s*=\s*TaskDialogResult\.(\w+)");
    private static readonly Regex Link = new(@"^CommandLink(\d)$");

    /// <summary>How many default buttons the source sets, either way.</summary>
    internal static int Count(string source) => Regex.Matches(source, @"DefaultButton\s*=\s*TaskDialogResult\.").Count;

    /// <summary>Each default button set before its dialog has it, with its line.</summary>
    internal static List<string> SetTooEarly(string source)
    {
        var problems = new List<string>();

        // In an object initializer: a command link is only added after it, a common button needs CommonButtons before it.
        foreach (Match made in Made.Matches(source))
        {
            string body = Initializer(source, made.Index + made.Length - 1, out int start);
            if (body == null) continue;
            foreach (Match set in InInitializer.Matches(body))
            {
                string button = set.Groups[1].Value;
                if (Link.IsMatch(button))
                    problems.Add(Line(source, start + set.Index) + ": " + button + " in the initializer, before the link is added");
                else if (!Holds(body.Substring(0, set.Index), button))
                    problems.Add(Line(source, start + set.Index) + ": " + button + " before CommonButtons holds it");
            }
        }

        // As a statement: the link has to be added before, or CommonButtons set before.
        foreach (Match set in InStatement.Matches(source))
        {
            string dialog = set.Groups[1].Value, button = set.Groups[2].Value;
            string before = source.Substring(0, set.Index);
            Match link = Link.Match(button);
            bool there = link.Success
                ? Regex.IsMatch(before, Regex.Escape(dialog) + @"\.AddCommandLink\(\s*TaskDialogCommandLinkId\.CommandLink" + link.Groups[1].Value + @"\b")
                : Holds(before, button);
            if (!there)
                problems.Add(Line(source, set.Index) + ": " + dialog + ".DefaultButton = " + button + " before the dialog has it");
        }
        return problems;
    }

    // A CommonButtons set in the text holds the button.
    private static bool Holds(string text, string button) =>
        Regex.Matches(text, @"CommonButtons\s*=\s*([^;,}]+)")
            .Any(common => Regex.IsMatch(common.Groups[1].Value, @"TaskDialogCommonButtons\." + button + @"\b"));

    private static string Line(string source, int index) => "line " + (source.Take(index).Count(c => c == '\n') + 1);

    // The text between the braces of the object initializer that follows the constructor's arguments; null when there's none.
    private static string Initializer(string source, int openParen, out int start)
    {
        start = -1;
        int close = Matching(source, openParen, '(', ')');
        if (close < 0) return null;
        int brace = close + 1;
        while (brace < source.Length && char.IsWhiteSpace(source[brace])) brace++;
        if (brace >= source.Length || source[brace] != '{') return null;
        int end = Matching(source, brace, '{', '}');
        if (end < 0) return null;
        start = brace + 1;
        return source.Substring(start, end - start);
    }

    // The index of the bracket that closes the one at open, past comments, strings and chars; -1 when there's none.
    private static int Matching(string source, int open, char opening, char closing)
    {
        int depth = 0;
        for (int i = open; i < source.Length; i++)
        {
            char c = source[i];
            char next = i + 1 < source.Length ? source[i + 1] : '\0';
            if (c == '/' && next == '/')
            {
                i = source.IndexOf('\n', i);
                if (i < 0) return -1;
            }
            else if (c == '/' && next == '*')
            {
                i = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (i < 0) return -1;
                i++;
            }
            else if (c == '"' || c == '\'')
            {
                i = PastLiteral(source, i);
            }
            else if (c == opening)
            {
                depth++;
            }
            else if (c == closing && --depth == 0)
            {
                return i;
            }
        }
        return -1;
    }

    // The index of a literal's closing quote: verbatim strings double their quotes, the others escape with a backslash.
    private static int PastLiteral(string source, int quote)
    {
        char mark = source[quote];
        string lead = source.Substring(Math.Max(0, quote - 2), Math.Min(2, quote));
        bool verbatim = mark == '"' && (lead.EndsWith("@") || lead == "@$");
        for (int i = quote + 1; i < source.Length; i++)
        {
            if (!verbatim && source[i] == '\\')
            {
                i++;
                continue;
            }
            if (source[i] != mark) continue;
            if (verbatim && i + 1 < source.Length && source[i + 1] == '"')
            {
                i++;
                continue;
            }
            return i;
        }
        return source.Length;
    }
}
