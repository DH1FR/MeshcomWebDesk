using MeshcomWebDesk.Models;
using MeshcomWebDesk.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace MeshcomWebDesk.Tests.Settings;

/// <summary>
/// Settings the user saves must come back unchanged after a restart. <see cref="SettingsService.SaveMeshcomSettingsAsync"/>
/// writes every property by hand, so a property that was added to <see cref="MeshcomSettings"/> but not to the writer
/// is silently lost – this test fails with the name of such a property.
/// </summary>
public sealed class SettingsPersistenceTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "mwd-tests-" + Guid.NewGuid().ToString("N"));

    public SettingsPersistenceTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch (IOException) { /* temp folder, the OS cleans up */ }
    }

    private (SettingsService Service, SettingsProtector Protector) CreateService()
    {
        var protector = new SettingsProtector(_dir, NullLogger<SettingsProtector>.Instance);
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [$"{MeshcomSettings.SectionName}:DataPath"] = _dir })
            .Build();
        return (new SettingsService(config, NullLogger<SettingsService>.Instance, protector), protector);
    }

    /// <summary>Loads the saved override file the way the app does: configuration binding, then the decrypting post-configure step.</summary>
    private MeshcomSettings Load(SettingsProtector protector)
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(_dir, "appsettings.override.json"), optional: false)
            .Build();
        var loaded = new MeshcomSettings();
        config.GetSection(MeshcomSettings.SectionName).Bind(loaded);
        new DecryptMeshcomSettingsPostConfigure(protector, new EphemeralDataProtectionProvider())
            .PostConfigure(null, loaded);
        return loaded;
    }

    /// <summary>
    /// Values that are rewritten on purpose when settings are saved or loaded, so they are not expected to come back as set.
    /// </summary>
    private static readonly string[] IntentionallyDifferent =
    [
        "GatewayAllDefaultApplied",   // one-time migration marker, always written as true
        "GatewayServer",              // the one-time migration (v1.18.4) forces "all" for a settings file that has no marker yet
        "MhMaxAgeDays",               // legacy: migrated into MhMaxAgeHours on load, never written back
        "CalendarBeacons.AnnounceLeadDays",    // legacy, replaced by AnnounceLeadTimes and no longer written (see CalendarBeaconEntry)
        "CalendarBeacons.AnnounceLeadHours",
    ];

    [Fact]
    public async Task Every_setting_survives_save_and_load()
    {
        var (service, protector) = CreateService();
        var original = SettingsReflection.Populate<MeshcomSettings>();

        await service.SaveMeshcomSettingsAsync(original);
        var loaded = Load(protector);

        var diffs = SettingsReflection.Without(SettingsReflection.Differences(original, loaded), IntentionallyDifferent);

        Assert.True(diffs.Count == 0,
            $"{diffs.Count} setting(s) are lost or changed by saving (add them to SettingsService.SaveMeshcomSettingsAsync):\n  "
            + string.Join("\n  ", diffs));
    }

    [Fact]
    public async Task Passwords_and_keys_are_not_stored_in_plain_text()
    {
        var (service, _) = CreateService();
        var s = new MeshcomSettings();
        s.Qrz.Password = "qrz-secret-pw";
        s.Ai.ApiKey = "ai-secret-key";
        s.Mqtt.Password = "mqtt-secret-pw";
        s.TelnetPassword = "telnet-secret-pw";
        s.TelemetryApiKey = "telemetry-secret-key";
        s.Database.MySqlConnectionString = "Server=db;Password=db-secret-pw";
        s.Database.InfluxToken = "influx-secret-token";

        await service.SaveMeshcomSettingsAsync(s);
        var file = await File.ReadAllTextAsync(Path.Combine(_dir, "appsettings.override.json"));

        foreach (var secret in new[] { "qrz-secret-pw", "ai-secret-key", "mqtt-secret-pw", "telnet-secret-pw",
                                       "telemetry-secret-key", "db-secret-pw", "influx-secret-token" })
            Assert.DoesNotContain(secret, file);
    }

    [Fact]
    public async Task Saving_twice_gives_the_same_settings()
    {
        var (service, protector) = CreateService();
        var original = SettingsReflection.Populate<MeshcomSettings>();

        await service.SaveMeshcomSettingsAsync(original);
        var first = Load(protector);
        await service.SaveMeshcomSettingsAsync(first);
        var second = Load(protector);

        Assert.Empty(SettingsReflection.Differences(first, second));
    }

    [Fact]
    public async Task Default_settings_survive_save_and_load()
    {
        var (service, protector) = CreateService();
        var original = new MeshcomSettings();

        await service.SaveMeshcomSettingsAsync(original);
        var loaded = Load(protector);

        var diffs = SettingsReflection.Without(SettingsReflection.Differences(original, loaded), IntentionallyDifferent);
        Assert.True(diffs.Count == 0, "defaults changed by saving:\n  " + string.Join("\n  ", diffs));
    }
}
