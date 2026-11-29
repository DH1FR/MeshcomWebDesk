using MeshcomWebDesk.Services.History;

namespace MeshcomWebDesk.Components.Pages;

/// <summary>Selection of one chart block on the charts page (shared object: the panel edits it, the page saves it).</summary>
public sealed class ChartPanelState
{
    public Guid Id { get; } = Guid.NewGuid();
    public List<string> Calls { get; } = [];
    public HashSet<HistoryMetric> Metrics { get; } = [HistoryMetric.Temp1];
}
