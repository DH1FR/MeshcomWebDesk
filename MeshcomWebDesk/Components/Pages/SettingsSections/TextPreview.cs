using MeshcomWebDesk.Services;

namespace MeshcomWebDesk.Components.Pages.SettingsSections;

internal static class TextPreview
{
    /// <summary>
    /// The text as it will be sent when it contains an expression block, otherwise unchanged – so the
    /// packet count / length shown in Settings reflects the result, not the longer expression source.
    /// </summary>
    public static string ExpandedForCount(this MeshcomUdpService udp, string? text, IReadOnlyDictionary<string, object?>? extra = null)
    {
        text ??= string.Empty;
        return MeshcomWebDesk.Helpers.TemplateExpressions.ContainsExpression(text)
            ? udp.PreviewVariables(text, null, extra)
            : text;
    }
}
