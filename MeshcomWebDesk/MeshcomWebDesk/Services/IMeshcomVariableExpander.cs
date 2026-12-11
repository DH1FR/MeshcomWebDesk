namespace MeshcomWebDesk.Services;

/// <summary>
/// Expands MeshCom template variables (e.g. {mycall}, {date}, {callsign}) in a text string.
/// </summary>
public interface IMeshcomVariableExpander
{
    /// <param name="template">Text with <c>{variable}</c> placeholders and optional <c>{= expression }</c> blocks.</param>
    /// <param name="callsign">Chat partner, for the caller-specific variables.</param>
    /// <param name="extra">Additional variables of the caller, keyed by name without braces (e.g. <c>title</c>).
    /// A <see cref="double"/> value is a number inside an expression; any value is inserted as text elsewhere.</param>
    string ExpandVariables(string template, string? callsign = null, IReadOnlyDictionary<string, object?>? extra = null);
}
