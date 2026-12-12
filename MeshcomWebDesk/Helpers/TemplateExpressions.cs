using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using NCalc;

namespace MeshcomWebDesk.Helpers;

/// <summary>
/// Looks up the value of a template variable for use inside an expression block.
/// Returns false when <paramref name="name"/> is not a known variable. <paramref name="value"/> is a
/// <see cref="double"/> for numeric variables, a <see cref="string"/> for text, and <c>null</c> when the
/// variable currently has no value (not configured, no data, stale).
/// </summary>
public delegate bool ExpressionVariableResolver(string name, out object? value);

/// <summary>
/// Expression blocks in templates: <c>{= expression }</c> is replaced by the result of the
/// <see href="https://github.com/ncalc/ncalc">NCalc</see> expression, e.g.
/// <c>{=if({node-temp} &lt; 3, 'Glatteisgefahr', '')}</c>.
/// <para>
/// Inside the expression the usual variables are written as <c>{name}</c>. They are <b>not</b> pasted into
/// the expression text: each one becomes a parameter that is bound to the variable's value, so a value coming
/// from the outside (a callsign, a QRZ name, a received telemetry packet) can never change the expression.
/// Text between quotes is left alone, so <c>'Akku von {callsign}'</c> stays a plain string; the usual variable
/// expansion fills it in after the expression has been evaluated.
/// </para>
/// <para>
/// A block that cannot be evaluated (syntax error, unknown variable) is replaced by an empty string – like any
/// variable without a value – and reported through the error callback.
/// </para>
/// </summary>
public static class TemplateExpressions
{
    /// <summary>Longest accepted expression (characters between <c>{=</c> and the closing brace).</summary>
    public const int MaxExpressionLength = 2000;

    // A line break with the blanks around it and the indentation of the next line(s)
    private static readonly Regex LineBreak = new(@"[ \t]*(?:\r\n|\r|\n)\s*", RegexOptions.Compiled);

    /// <summary>
    /// A text may be written over several lines (a longer expression is easier to read that way), but a message is
    /// one line: every line break together with the indentation of the following line becomes a single blank,
    /// leading and trailing breaks disappear. Text without a line break is returned unchanged.
    /// </summary>
    public static string NormalizeLineBreaks(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOfAny(['\r', '\n']) < 0) return text ?? string.Empty;
        return LineBreak.Replace(text, " ").Trim();
    }

    internal const string BlockStart = "{=";

    public static bool ContainsExpression(string? text) =>
        text is not null && text.Contains(BlockStart, StringComparison.Ordinal);

    /// <summary>
    /// Replaces every <c>{= … }</c> block in <paramref name="template"/> by its result. A block without a
    /// closing brace is left as it is.
    /// </summary>
    /// <param name="onError">Called with the expression text and the reason for every block that failed.</param>
    public static string Expand(string template, ExpressionVariableResolver resolve, Action<string, string>? onError = null)
    {
        if (!ContainsExpression(template)) return template;
        template = NormalizeLineBreaks(template);

        var sb  = new StringBuilder(template.Length);
        var pos = 0;
        while (pos < template.Length)
        {
            var start = template.IndexOf(BlockStart, pos, StringComparison.Ordinal);
            if (start < 0) { sb.Append(template, pos, template.Length - pos); break; }

            sb.Append(template, pos, start - pos);
            var end = FindBlockEnd(template, start + BlockStart.Length);
            if (end < 0) { sb.Append(template, start, template.Length - start); break; }

            var body = template.Substring(start + BlockStart.Length, end - start - BlockStart.Length);
            try
            {
                sb.Append(Evaluate(body, resolve));
            }
            catch (Exception ex)
            {
                onError?.Invoke(body.Trim(), Describe(ex));
            }
            pos = end + 1;
        }
        return sb.ToString();
    }

    /// <summary>
    /// Checks every expression block of <paramref name="template"/>: syntax, length, unknown variables and a trial
    /// evaluation with the values <paramref name="resolve"/> returns. Returns one message per faulty block
    /// (expression text first), empty when all are fine.
    /// </summary>
    public static IReadOnlyList<string> Check(string template, ExpressionVariableResolver resolve)
    {
        var errors = new List<string>();
        if (!ContainsExpression(template)) return errors;
        template = NormalizeLineBreaks(template);

        var pos = 0;
        while (pos < template.Length)
        {
            var start = template.IndexOf(BlockStart, pos, StringComparison.Ordinal);
            if (start < 0) break;

            var end = FindBlockEnd(template, start + BlockStart.Length);
            if (end < 0) { errors.Add("{=… – missing closing }"); break; }

            var body = template.Substring(start + BlockStart.Length, end - start - BlockStart.Length);
            try
            {
                var (expr, names) = Prepare(body);
                foreach (var name in names)
                    if (!resolve(name, out _))
                        throw new ArgumentException($"unknown variable {{{name}}}");
                if (expr.HasErrors())
                    throw new FormatException("syntax error");
                Evaluate(body, resolve);   // runtime problems with the current values (e.g. text + number)
            }
            catch (Exception ex)
            {
                errors.Add($"{{={body.Trim()}}} – {Describe(ex)}");
            }
            pos = end + 1;
        }
        return errors;
    }

    /// <summary>Evaluates one expression (the text between <c>{=</c> and the closing brace) and formats the result.</summary>
    public static string Evaluate(string body, ExpressionVariableResolver resolve)
    {
        var (expr, names) = Prepare(body);
        for (var i = 0; i < names.Count; i++)
        {
            if (!resolve(names[i], out var value))
                throw new ArgumentException($"unknown variable {{{names[i]}}}");
            expr.Parameters[ParamName(i)] = value;
        }
        return Format(expr.Evaluate());
    }

    // ── internals ──────────────────────────────────────────────────────────────────────────────────

    private static string ParamName(int index) => "v" + index.ToString(CultureInfo.InvariantCulture);

    /// <summary>Builds the NCalc expression (variables rewritten to parameters) and returns the variable names in parameter order.</summary>
    private static (Expression Expr, List<string> Names) Prepare(string body)
    {
        if (body.Length > MaxExpressionLength)
            throw new ArgumentException($"expression longer than {MaxExpressionLength} characters");

        var names     = new List<string>();
        var rewritten = Rewrite(body, names);

        var expr = new Expression(rewritten, CultureInfo.InvariantCulture)
        {
            Options = ExpressionOptions.NoCache | ExpressionOptions.AllowNullParameter | ExpressionOptions.IgnoreCaseAtBuiltInFunctions,
        };
        // has(x): true when the variable has a value (a missing or stale measurement is null).
        expr.Functions["has"] = data => HasValue(data.Evaluate(0));
        expr.Functions["Has"] = data => HasValue(data.Evaluate(0));
        return (expr, names);
    }

    private static bool HasValue(object? v) => v is not null && (v is not string s || s.Length > 0);

    /// <summary>
    /// Index of the <c>}</c> that closes the block whose body starts at <paramref name="from"/>, or -1.
    /// Braces of nested <c>{variable}</c>s are balanced; braces inside quoted text are ignored.
    /// </summary>
    internal static int FindBlockEnd(string text, int from)
    {
        var depth = 1;
        var quote = '\0';
        for (var i = from; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0')
            {
                if (c == '\\') i++;
                else if (c == quote) quote = '\0';
                continue;
            }
            switch (c)
            {
                case '\'' or '"': quote = c; break;
                case '{':         depth++;   break;
                case '}':
                    if (--depth == 0) return i;
                    break;
            }
        }
        return -1;
    }

    /// <summary>
    /// Replaces each <c>{name}</c> outside quoted text by a parameter <c>[vN]</c> and collects the names
    /// (the same variable used twice shares one parameter).
    /// </summary>
    private static string Rewrite(string body, List<string> names)
    {
        var sb    = new StringBuilder(body.Length);
        var quote = '\0';
        for (var i = 0; i < body.Length; i++)
        {
            var c = body[i];
            if (quote != '\0')
            {
                sb.Append(c);
                if (c == '\\' && i + 1 < body.Length) sb.Append(body[++i]);
                else if (c == quote) quote = '\0';
                continue;
            }
            if (c is '\'' or '"') { quote = c; sb.Append(c); continue; }
            if (c != '{') { sb.Append(c); continue; }

            var close = body.IndexOf('}', i + 1);
            var inner = close < 0 ? null : body.Substring(i + 1, close - i - 1);
            if (inner is null || inner.Contains('{'))
                throw new FormatException("unbalanced { in expression");
            inner = inner.Trim();
            if (inner.Length == 0)
                throw new FormatException("empty variable {}");

            var index = names.FindIndex(n => string.Equals(n, inner, StringComparison.OrdinalIgnoreCase));
            if (index < 0) { names.Add(inner); index = names.Count - 1; }
            sb.Append('[').Append(ParamName(index)).Append(']');
            i = close;
        }
        if (quote != '\0') throw new FormatException("unterminated text (missing closing quote)");
        return sb.ToString();
    }

    private static string Format(object? result) => result switch
    {
        null           => string.Empty,
        string s       => s,
        bool b         => b ? "true" : "false",
        double d       => double.IsFinite(d) ? d.ToString("0.######", CultureInfo.InvariantCulture) : string.Empty,
        float f        => double.IsFinite(f) ? f.ToString("0.######", CultureInfo.InvariantCulture) : string.Empty,
        IFormattable x => x.ToString(null, CultureInfo.InvariantCulture),
        _              => result.ToString() ?? string.Empty,
    };

    private static string Describe(Exception ex) => ex switch
    {
        NCalc.Exceptions.NCalcParserException => "syntax error",
        NCalc.Exceptions.NCalcFunctionNotFoundException f => $"unknown function {f.Message}",
        // "text + number": NCalc tries to add them. Text with variables belongs inside the quotes: 'Akku {node-batt}'.
        FormatException when ex.Message.Contains("not in a correct format", StringComparison.OrdinalIgnoreCase)
            => "text and number cannot be added with + – put the variable inside the quotes instead, e.g. 'H{hour}'",
        _ => ex.Message,
    };
}
