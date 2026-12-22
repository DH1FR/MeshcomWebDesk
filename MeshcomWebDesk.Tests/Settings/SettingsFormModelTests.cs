using System.Reflection;
using MeshcomWebDesk.Models;

namespace MeshcomWebDesk.Tests.Settings;

/// <summary>
/// The settings page edits a <c>FormModel</c> that is built from the loaded settings (page start, backup import) and turned
/// back into settings when the user saves. A setting that one of the two mappings forgets is lost on save – this test fails
/// with its name.
/// </summary>
public class SettingsFormModelTests
{
    private static readonly Type FormModel = typeof(MeshcomSettings).Assembly
        .GetType("MeshcomWebDesk.Components.Pages.Settings", throwOnError: true)!
        .GetNestedType("FormModel", BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Settings.FormModel not found – was it renamed?");

    private static MeshcomSettings RoundTrip(MeshcomSettings s)
    {
        var form = FormModel.GetMethod("FromSettings", BindingFlags.Public | BindingFlags.Static)!.Invoke(null, [s])!;
        return (MeshcomSettings)FormModel.GetMethod("ToSettings", BindingFlags.Public | BindingFlags.Instance)!.Invoke(form, null)!;
    }

    /// <summary>The page always takes the primary node's connection from the top-level fields – make the test data agree with that.</summary>
    private static MeshcomSettings PopulatedSettings()
    {
        var s = SettingsReflection.Populate<MeshcomSettings>();
        s.ReplyDelaySeconds = 10;                                   // the form limits it to 0–30
        foreach (var w in s.WebLinks) w.Url = "https://example.org/" + w.Name;   // links without a valid URL are dropped on save
        for (var i = 0; i < s.Nodes.Count; i++) s.Nodes[i].IsPrimary = i == 0;
        var primary = s.Nodes[0];
        primary.Callsign   = s.MyCallsign;
        primary.DeviceIp   = s.DeviceIp;
        primary.DevicePort = s.DevicePort;
        primary.ListenIp   = s.ListenIp;
        primary.ListenPort = s.ListenPort;
        return s;
    }

    /// <summary>Values that are not carried by the form or rewritten on purpose (see FromSettings / ToSettings).</summary>
    private static readonly string[] IntentionallyDifferent =
    [
        "GatewayAllDefaultApplied",              // migration marker, not part of the form; SettingsService writes it on every save
        "MhMaxAgeDays",                          // legacy, migrated into MhMaxAgeHours on load
        "CalendarBeacons.AnnounceLeadDays",      // legacy, replaced by AnnounceLeadTimes
        "CalendarBeacons.AnnounceLeadHours",
        "TelemetryApiEnabled",                   // only stays on without a weather provider – see the separate test below
    ];

    [Fact]
    public void Every_setting_survives_the_settings_form()
    {
        var original = PopulatedSettings();
        var back = RoundTrip(original);

        var diffs = SettingsReflection.Without(SettingsReflection.Differences(original, back), IntentionallyDifferent);

        Assert.True(diffs.Count == 0,
            $"{diffs.Count} setting(s) are lost or changed by the settings form (check FormModel.FromSettings / ToSettings):\n  "
            + string.Join("\n  ", diffs));
    }

    [Fact]
    public void Default_settings_survive_the_settings_form()
    {
        var original = new MeshcomSettings();
        original.Nodes.Add(new NodeProfile { IsPrimary = true, Callsign = original.MyCallsign });
        original.ConsoleMode = "hmac";   // the old default "tls" is turned into "hmac" by the form

        var diffs = SettingsReflection.Without(SettingsReflection.Differences(original, RoundTrip(original)), IntentionallyDifferent);
        Assert.True(diffs.Count == 0, "defaults changed by the settings form:\n  " + string.Join("\n  ", diffs));
    }

    [Fact]
    public void Telemetry_api_stays_enabled_without_a_weather_provider()
    {
        var original = PopulatedSettings();
        original.WeatherApi.Provider = WeatherProvider.None;
        original.TelemetryApiEnabled = true;

        Assert.True(RoundTrip(original).TelemetryApiEnabled);
    }

    [Fact]
    public void Telemetry_api_is_switched_off_when_a_weather_provider_is_chosen()
    {
        var original = PopulatedSettings();
        original.WeatherApi.Provider = WeatherProvider.Awekas;
        original.TelemetryApiEnabled = true;

        Assert.False(RoundTrip(original).TelemetryApiEnabled);   // the two are mutually exclusive in the UI
    }

    [Fact]
    public void Legacy_tls_console_mode_becomes_hmac()
    {
        var original = PopulatedSettings();
        original.ConsoleMode = "tls";

        Assert.Equal("hmac", RoundTrip(original).ConsoleMode);
    }

    [Fact]
    public void Reply_delay_is_limited_to_the_range_of_the_form()
    {
        var original = PopulatedSettings();
        original.ReplyDelaySeconds = 500;

        Assert.Equal(30, RoundTrip(original).ReplyDelaySeconds);
    }
}
