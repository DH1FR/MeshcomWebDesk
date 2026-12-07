namespace MeshcomWebDesk.Models;

/// <summary>
/// One value read from the telemetry JSON file through a <see cref="TelemetryMappingEntry"/>.
/// Feeds the single-value template variables <c>{tele:Label}</c> and the role aliases
/// (<c>{temp}</c>, <c>{humidity}</c>, <c>{pressure}</c>, <c>{temp2}</c>, <c>{qnh}</c>, <c>{gasres}</c>, <c>{co2}</c>).
/// </summary>
/// <param name="Label">Mapping label (falls back to the JSON key when the label is empty).</param>
/// <param name="ExplicitRole">The role set on the mapping entry, lower-case; empty when none.</param>
/// <param name="EffectiveRole">Explicit role, otherwise the role guessed from the unit (map popup only).</param>
/// <param name="Value">Numeric value.</param>
/// <param name="Text">Formatted value including the unit, e.g. <c>22.5°C</c>.</param>
public sealed record TelemetryValue(string Label, string ExplicitRole, string EffectiveRole, double Value, string Text);
