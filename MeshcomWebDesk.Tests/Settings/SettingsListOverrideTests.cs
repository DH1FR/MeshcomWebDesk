using MeshcomWebDesk.Helpers;
using MeshcomWebDesk.Models;
using Microsoft.Extensions.Configuration;

namespace MeshcomWebDesk.Tests.Settings;

/// <summary>Layers appsettings.json and the saved override file like Program.cs does.</summary>
public sealed class SettingsListOverrideTests : IDisposable
{
    private const string Defaults = """
        { "Meshcom": {
            "Groups": [ "#262", "#2626", "#26261" ],
            "BotCommands": [ { "Name": "info", "Response": "default" } ],
            "WatchCallsigns": [ "DL0BASE" ] } }
        """;

    private readonly string _dir = Directory.CreateTempSubdirectory("mcwd-lists").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private MeshcomSettings Load(string? overrideJson)
    {
        var baseFile = Path.Combine(_dir, "appsettings.json");
        var overrideFile = Path.Combine(_dir, "appsettings.override.json");
        File.WriteAllText(baseFile, Defaults);
        if (overrideJson is not null) File.WriteAllText(overrideFile, overrideJson);

        var config = new ConfigurationBuilder()
            .AddJsonFile(baseFile)
            .AddJsonFile(overrideFile, optional: true)
            .Build();
        var settings = new MeshcomSettings();
        config.GetSection(MeshcomSettings.SectionName).Bind(settings);
        SettingsListOverride.Apply(settings, overrideFile);
        return settings;
    }

    [Fact]
    public void Shorter_saved_list_does_not_get_default_entries_back()
    {
        var s = Load("""{ "Meshcom": { "Groups": [ "#262", "#9" ] } }""");

        Assert.Equal(["#262", "#9"], s.Groups);
    }

    [Fact]
    public void Emptied_lists_stay_empty()
    {
        var s = Load("""{ "Meshcom": { "Groups": [], "BotCommands": [] } }""");

        Assert.Empty(s.Groups);
        Assert.Empty(s.BotCommands);
    }

    [Fact]
    public void Saved_list_entries_are_not_mixed_with_default_entries()
    {
        var s = Load("""{ "Meshcom": { "BotCommands": [ { "Name": "wx" } ] } }""");

        var cmd = Assert.Single(s.BotCommands);
        Assert.Equal("wx", cmd.Name);
        Assert.NotEqual("default", cmd.Response);
    }

    [Fact]
    public void Lists_missing_in_the_saved_file_keep_the_configured_entries()
    {
        var s = Load("""{ "Meshcom": { "Groups": [ "#9" ] } }""");

        Assert.Equal(["DL0BASE"], s.WatchCallsigns);
        Assert.Single(s.BotCommands);
    }

    [Fact]
    public void Without_a_saved_file_the_defaults_apply()
    {
        var s = Load(null);

        Assert.Equal(3, s.Groups.Count);
    }
}
