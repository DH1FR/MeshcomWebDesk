using System.Text;
using System.Text.RegularExpressions;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// Lays out the <c>{= … }</c> blocks of a text readably: a long expression is split over several lines, one argument
/// per line, indented by nesting depth. Only blanks and line breaks between the parts of an expression change – the
/// text that is sent stays exactly the same (every line break becomes one blank, see
/// <see cref="TemplateExpressions.NormalizeLineBreaks"/>). Text outside the blocks, quoted text and
/// <c>{variable}</c>s are never touched. Formatting an already formatted text changes nothing.
/// </summary>
public static class ExpressionFormatter
{
    /// <summary>Column up to which a line may run before an argument list is broken.</summary>
    private const int Width = 70;
    private const int Indent = 2;

    private static readonly Regex LineBreak = new(@"[ \t]*(?:\r\n|\r|\n)\s*", RegexOptions.Compiled);

    // A piece of an expression: plain text or a parenthesised argument list
    private abstract record Part;
    private sealed record Text(string Value) : Part;
    private sealed record Group(List<List<Part>> Args) : Part;

    /// <summary>
    /// Returns <paramref name="text"/> with every expression block laid out. A block that cannot be read (unbalanced
    /// parentheses, unterminated quote, missing closing brace) is left as it is.
    /// </summary>
    public static string Format(string? text)
    {
        if (string.IsNullOrEmpty(text) || !TemplateExpressions.ContainsExpression(text)) return text ?? string.Empty;

        var sb  = new StringBuilder(text.Length + 64);
        var pos = 0;
        while (pos < text.Length)
        {
            var start = text.IndexOf(TemplateExpressions.BlockStart, pos, StringComparison.Ordinal);
            if (start < 0) { sb.Append(text, pos, text.Length - pos); break; }

            var bodyStart = start + TemplateExpressions.BlockStart.Length;
            var end = TemplateExpressions.FindBlockEnd(text, bodyStart);
            if (end < 0) { sb.Append(text, pos, text.Length - pos); break; }

            sb.Append(text, pos, start - pos);
            var body = text.Substring(bodyStart, end - bodyStart);
            sb.Append(FormatBlock(body) ?? text.Substring(start, end - start + 1));
            pos = end + 1;
        }
        return sb.ToString();
    }

    /// <summary>The block <c>{= … }</c> for <paramref name="body"/>, or null when the body cannot be read.</summary>
    private static string? FormatBlock(string body)
    {
        var i = 0;
        var parts = Parse(body, ref i, nested: false);
        if (parts is null) return null;

        var flat = Flat(parts);
        if (flat.Length == 0) return "{=}";
        if (flat.Length + Indent <= Width) return "{= " + flat + " }";

        var sb = new StringBuilder("{=\n").Append(' ', Indent);
        Render(parts, Indent, 0, sb);
        return sb.Append("\n}").ToString();
    }

    // ── parsing ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads one argument (or the whole body) up to a comma or closing parenthesis of the enclosing group.
    /// Blanks are collapsed, quoted text and <c>{variables}</c> are copied unchanged. Null = unreadable.
    /// </summary>
    private static List<Part>? Parse(string s, ref int i, bool nested)
    {
        var parts = new List<Part>();
        var text  = new StringBuilder();

        void FlushText()
        {
            if (text.Length > 0) { parts.Add(new Text(text.ToString())); text.Clear(); }
        }

        for (; i < s.Length; i++)
        {
            var c = s[i];
            if (char.IsWhiteSpace(c))
            {
                if (text.Length == 0 ? parts.Count > 0 : text[^1] != ' ') text.Append(' ');   // collapse; none at the start of an argument
                continue;
            }
            if (c is '\'' or '"')
            {
                var close = FindQuoteEnd(s, i);
                if (close < 0) return null;
                // line breaks inside quoted text become one blank, as they do when the text is sent
                text.Append(LineBreak.Replace(s.Substring(i, close - i + 1), " "));
                i = close;
                continue;
            }
            if (c == '{')
            {
                var close = s.IndexOf('}', i + 1);
                if (close < 0) return null;
                text.Append(s, i, close - i + 1);
                i = close;
                continue;
            }
            if (c == '(')
            {
                FlushText();
                i++;
                var args = new List<List<Part>>();
                while (true)
                {
                    var arg = Parse(s, ref i, nested: true);
                    if (arg is null || i >= s.Length) return null;   // unreadable or no closing parenthesis
                    args.Add(arg);
                    if (s[i] == ')') break;
                    // s[i] == ','  → next argument
                    i++;
                }
                if (args.Count == 1 && args[0].Count == 0) args.Clear();   // "()" – no arguments
                parts.Add(new Group(args));
                continue;
            }
            if (c is ')' or ',')
            {
                if (!nested) { if (c == ')') return null; text.Append(c); continue; }   // a stray comma outside any call is plain text
                break;
            }
            text.Append(c);
        }
        FlushText();
        Trim(parts);
        return parts;
    }

    private static int FindQuoteEnd(string s, int open)
    {
        var quote = s[open];
        for (var i = open + 1; i < s.Length; i++)
        {
            if (s[i] == '\\') i++;
            else if (s[i] == quote) return i;
        }
        return -1;
    }

    /// <summary>Removes the blanks at the start and end of an argument.</summary>
    private static void Trim(List<Part> parts)
    {
        if (parts.Count == 0) return;
        if (parts[0] is Text first) { var t = first.Value.TrimStart(); if (t.Length == 0) parts.RemoveAt(0); else parts[0] = new Text(t); }
        if (parts.Count == 0) return;
        if (parts[^1] is Text last) { var t = last.Value.TrimEnd(); if (t.Length == 0) parts.RemoveAt(parts.Count - 1); else parts[^1] = new Text(t); }
    }

    // ── layout ─────────────────────────────────────────────────────────────────────────────────────

    private static string Flat(List<Part> parts)
    {
        var sb = new StringBuilder();
        foreach (var p in parts)
        {
            if (p is Text t) sb.Append(t.Value);
            else
            {
                var g = (Group)p;
                sb.Append('(');
                for (var a = 0; a < g.Args.Count; a++)
                {
                    if (a > 0) sb.Append(", ");
                    sb.Append(Flat(g.Args[a]));
                }
                sb.Append(')');
            }
        }
        return sb.ToString();
    }

    /// <summary>
    /// Writes <paramref name="parts"/> to <paramref name="sb"/>; the current line is already indented to
    /// <paramref name="indent"/>. <paramref name="tail"/> is what still follows on the last line (a comma).
    /// </summary>
    private static void Render(List<Part> parts, int indent, int tail, StringBuilder sb)
    {
        foreach (var p in parts)
        {
            if (p is Text t) { sb.Append(t.Value); continue; }

            var g    = (Group)p;
            var flat = Flat([g]);
            var col  = ColumnOf(sb);
            if (g.Args.Count == 0 || col + flat.Length + tail <= Width) { sb.Append(flat); continue; }

            sb.Append("(\n");
            for (var a = 0; a < g.Args.Count; a++)
            {
                var last = a == g.Args.Count - 1;
                sb.Append(' ', indent + Indent);
                Render(g.Args[a], indent + Indent, last ? 0 : 1, sb);
                if (!last) sb.Append(',');
                sb.Append('\n');
            }
            sb.Append(' ', indent).Append(')');
        }
    }

    private static int ColumnOf(StringBuilder sb)
    {
        for (var i = sb.Length - 1; i >= 0; i--)
            if (sb[i] == '\n') return sb.Length - i - 1;
        return sb.Length;
    }
}
