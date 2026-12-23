using MeshcomWebDesk.Components;
using MeshcomWebDesk.Models;
using MeshcomWebDesk.Services;
using MeshcomWebDesk.Services.Bot;
using MeshcomWebDesk.Services.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Options;
using Serilog;
using System.Diagnostics;

// When running as a Windows Service the working directory defaults to System32.
// Must be set BEFORE CreateBuilder so the content root (appsettings.json, wwwroot, …)
// resolves to the executable's directory instead of System32.
Environment.CurrentDirectory = AppContext.BaseDirectory;

// ── --version argument ────────────────────────────────────────────────────────
if (args.Contains("--version"))
{
    var ver = System.Reflection.Assembly.GetExecutingAssembly()
        .GetName().Version?.ToString(3) ?? "?";

    // Read license token and callsign directly from settings files (no DI needed).
    var licenseInfo = "Free unlicensed version";
    try
    {
        var baseConfig = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .Build();
        var versionDataPath = baseConfig.GetSection("MeshcomSettings").GetValue<string>("DataPath") ?? "data";
        var versionCfg = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile(Path.Combine(versionDataPath, "appsettings.override.json"), optional: true)
            .Build();

        var callsign  = versionCfg.GetSection("MeshcomSettings").GetValue<string>("MyCallsign") ?? "";
        var token     = versionCfg.GetSection("MeshcomSettings:License").GetValue<string>("Token") ?? "";
        var callBase  = callsign.Contains('-') ? callsign[..callsign.IndexOf('-')] : callsign;

        if (!string.IsNullOrWhiteSpace(token) && !string.IsNullOrWhiteSpace(callBase))
        {
            // Quick token decode – extract Callsign field without full RSA validation.
            var parts = token.Split('.');
            if (parts.Length == 2)
            {
                var json   = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(parts[0]));
                using var doc = System.Text.Json.JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("Callsign", out var cs))
                {
                    var tokenCall = cs.GetString() ?? "";
                    if (string.Equals(tokenCall, callBase, StringComparison.OrdinalIgnoreCase))
                        licenseInfo = $"Licensed for {tokenCall}";
                }
            }
        }
    }
    catch { /* settings not readable – show unlicensed */ }

    Console.WriteLine($"MeshCom WebDesk v{ver} – {licenseInfo}");
    return;
}

// ── --reset-password [new password] ───────────────────────────────────────────
// Emergency exit when the access password is forgotten (also: docker exec <container> ./MeshcomWebDesk --reset-password).
// Without a value the protection is switched off; with one it stays on under the new password.
// Changes only access.json in the data folder and exits – no web server is started.
{
    var resetIdx = Array.IndexOf(args, "--reset-password");
    if (resetIdx >= 0)
    {
        var newPw = resetIdx + 1 < args.Length && !args[resetIdx + 1].StartsWith("--") ? args[resetIdx + 1] : null;
        if (newPw is { Length: > 0 and < MeshcomWebDesk.Services.Access.AccessPassword.MinLength })
        {
            Console.Error.WriteLine($"The new password needs at least {MeshcomWebDesk.Services.Access.AccessPassword.MinLength} characters.");
            Environment.Exit(1);
        }
        var resetDir = MeshcomWebDesk.Services.Access.AccessStore.ResolveDataPath(args);
        MeshcomWebDesk.Services.Access.AccessStore.Reset(resetDir, newPw);
        Console.WriteLine(newPw is null
            ? $"Access protection is switched off and all devices are signed out ({MeshcomWebDesk.Services.Access.AccessStore.FilePath(resetDir)}). Set a new password in Settings > Access protection."
            : $"New access password set, all devices are signed out ({MeshcomWebDesk.Services.Access.AccessStore.FilePath(resetDir)}).");
        return;
    }
}

static void TryCreateDirectory(string path, string label)
{
    try
    {
        Directory.CreateDirectory(path);
    }
    catch (UnauthorizedAccessException ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Error.WriteLine($"""

  [FATAL] Cannot create directory for '{label}': {path}
          Access denied – the current user has no write permission for this path.

          Possible causes:
            • The path is a Linux/Docker-style path (e.g. /app) used on Windows.
              Fix: set  DataPath=./data  and  LogPath=./logs  in appsettings.json.
            • Docker: the container runs as a non-root user and /app is not writable.
              Fix: mount a writable volume, e.g.  -v ./data:/app/data
            • Direct install: the app directory is not writable by the service account.
              Fix: grant write permission on '{path}' to the service account.

          Original error: {ex.Message}
  """);
        Console.ResetColor();
        Environment.Exit(1);
    }
}

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseWindowsService(options => options.ServiceName = "MeshcomWebDesk");

// ── Banner ────────────────────────────────────────────────────────────────────
var bannerVersion = System.Reflection.Assembly.GetExecutingAssembly()
    .GetName().Version?.ToString(3) ?? "?";
Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine($"""

  ███╗   ███╗███████╗███████╗██╗  ██╗ ██████╗ ██████╗ ███╗   ███╗
  ████╗ ████║██╔════╝██╔════╝██║  ██║██╔════╝██╔═══██╗████╗ ████║
  ██╔████╔██║█████╗  ███████╗███████║██║     ██║   ██║██╔████╔██║
  ██║╚██╔╝██║██╔══╝  ╚════██║██╔══██║██║     ██║   ██║██║╚██╔╝██║
  ██║ ╚═╝ ██║███████╗███████║██║  ██║╚██████╗╚██████╔╝██║ ╚═╝ ██║
  ╚═╝     ╚═╝╚══════╝╚══════╝╚═╝  ╚═╝ ╚═════╝ ╚═════╝ ╚═╝     ╚═╝
    ██╗    ██╗███████╗██████╗ ██████╗ ███████╗███████╗██╗  ██╗
    ██║    ██║██╔════╝██╔══██╗██╔══██╗██╔════╝██╔════╝██║ ██╔╝
    ██║ █╗ ██║█████╗  ██████╔╝██║  ██║█████╗  ███████╗█████╔╝ 
    ██║███╗██║██╔══╝  ██╔══██╗██║  ██║██╔══╝  ╚════██║██╔═██╗ 
    ╚███╔███╔╝███████╗██████╔╝██████╔╝███████╗███████║██║  ██╗
     ╚══╝╚══╝ ╚══════╝╚═════╝ ╚═════╝ ╚══════╝╚══════╝╚═╝  ╚═╝
                         v{bannerVersion}
  https://github.com/DH1FR/MeshcomWebDesk

""");
Console.ResetColor();

// Read Meshcom settings early for log path configuration
var meshcomSection = builder.Configuration.GetSection(MeshcomSettings.SectionName);
var logPath = meshcomSection.GetValue<string>("LogPath") ?? @"C:\Temp\Logs";
var retainDays = meshcomSection.GetValue<int?>("LogRetainDays") ?? 30;

// Load user-written settings override from DataPath (writable volume in Docker).
// This file is created by SettingsService when the user saves settings via the UI.
// It is layered on top of appsettings.json so a Docker read-only mount still works.
var dataPath = meshcomSection.GetValue<string>("DataPath") ?? @"C:\Temp\MeshcomData";
TryCreateDirectory(dataPath, "DataPath");
// Docker without a shell: MESHCOM_RESET_ACCESS=1 switches the access protection off at this start
// (remove the variable afterwards, otherwise a password set later is wiped at every restart).
var accessResetByEnv = Environment.GetEnvironmentVariable("MESHCOM_RESET_ACCESS") is { } resetEnv
    && (resetEnv == "1" || resetEnv.Equals("true", StringComparison.OrdinalIgnoreCase));
if (accessResetByEnv)
    MeshcomWebDesk.Services.Access.AccessStore.Reset(dataPath, null);
// Self-update: may roll back a new version that keeps failing to start (does not return in that case).
MeshcomWebDesk.Services.Update.FileSwap.ConfigureExcludes(dataPath, logPath);
MeshcomWebDesk.Services.Update.UpdateRecovery.OnStartup(dataPath);
var overrideFile = Path.Combine(dataPath, "appsettings.override.json");
builder.Configuration.AddJsonFile(overrideFile, optional: true, reloadOnChange: true);

TryCreateDirectory(logPath, "LogPath");

var botExternalCommandsPath = meshcomSection.GetValue<string>("BotExternalCommandsPath") ?? string.Empty;
if (!string.IsNullOrWhiteSpace(botExternalCommandsPath))
    TryCreateDirectory(botExternalCommandsPath, "BotExternalCommandsPath");

var logFile = Path.Combine(logPath, "MeshcomWebDesk-.log");

// Enable Static Web Assets when running directly from the build output (not published).
// Without this, a warning is logged and CSS/JS fingerprinting may not resolve correctly.
// For published binaries (GitHub Releases, Docker) this call is a no-op.
builder.WebHost.UseStaticWebAssets();

builder.Host.UseSerilog((context, config) => config
    .ReadFrom.Configuration(context.Configuration)
    // Console: suppress DB-insert Information logs – they appear in the log file only.
    .WriteTo.Logger(lc => lc
        .MinimumLevel.Override("MeshcomWebDesk.Services.Database",  Serilog.Events.LogEventLevel.Warning)
        .MinimumLevel.Override("MeshcomWebDesk.Services.QrzService", Serilog.Events.LogEventLevel.Warning)
        .WriteTo.Console())
    .WriteTo.File(
        logFile,
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: retainDays,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {Message:lj}{NewLine}{Exception}"));

// Bind MeshCom settings from configuration
builder.Services.Configure<MeshcomSettings>(meshcomSection);
// Lists in the saved override file replace those of appsettings.json instead of being merged entry by entry.
// Must stay before DecryptMeshcomSettingsPostConfigure (post-configure steps run in registration order).
builder.Services.PostConfigure<MeshcomSettings>(o => MeshcomWebDesk.Helpers.SettingsListOverride.Apply(o, overrideFile));
// Fresh install (no override file written yet): pre-fill the official MeshCom group labels.
// Done here instead of in the property initializer – the configuration binder appends to
// list defaults, which duplicated the entries on every start. Once the user has saved
// settings the override file exists and an intentionally emptied list stays empty.
builder.Services.PostConfigure<MeshcomSettings>(o =>
{
    if (o.GroupLabels.Count == 0 && !File.Exists(overrideFile))
        o.GroupLabels = GroupLabelEntry.Defaults;
});
// Register the resolved log path so services (e.g. ConsoleLogService) can use it
// independent of whether appsettings.override.json has overwritten LogPath with "".
builder.Services.AddSingleton(new ResolvedLogPath(logPath));
// Decrypt sensitive fields (connection strings, tokens, passwords) after loading.
// Values encrypted by SettingsService carry a "dp:" prefix; plain-text values pass through.
builder.Services.AddSingleton<IPostConfigureOptions<MeshcomSettings>,
                               DecryptMeshcomSettingsPostConfigure>();

// Persist Data Protection keys to disk so antiforgery tokens survive container restarts.
// Docker: override via DATAPROTECTION_KEYPATH env variable (e.g. /app/keys).
// Direct start: stored in dataPath/keys next to the other application data.
var keyPath = Environment.GetEnvironmentVariable("DATAPROTECTION_KEYPATH") ?? Path.Combine(dataPath, "keys");
TryCreateDirectory(keyPath, "DATAPROTECTION_KEYPATH / keys");
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new System.IO.DirectoryInfo(keyPath));

// Platform-independent AES-256-GCM encryption for sensitive settings fields.
// The key file (settings.key) is stored alongside the Data Protection keys and can
// be shared between Windows and Linux so that settings saved on one platform are
// readable on any other.
builder.Services.AddSingleton<ISettingsProtector>(sp =>
    new SettingsProtector(keyPath, sp.GetRequiredService<ILogger<SettingsProtector>>()));

// Register services
builder.Services.AddSingleton<QsoSummaryService>();
builder.Services.AddSingleton<AttentionService>();
builder.Services.AddSingleton<ChatService>();
builder.Services.AddSingleton<IBotCommand, VersionCommand>();
builder.Services.AddSingleton<IBotCommand, TimeCommand>();
builder.Services.AddSingleton<IBotCommand, MhCommand>();
builder.Services.AddSingleton<IBotCommand, PingCommand>();
builder.Services.AddSingleton<IBotCommand, RxCommand>();
builder.Services.AddSingleton<IBotCommand, EchoCommand>();
builder.Services.AddSingleton<IBotCommand, MeshcomWebDesk.Services.Bot.WeatherStatusCommand>();
builder.Services.AddSingleton<ExternalProcessRunner>();
builder.Services.AddSingleton<BotCommandService>();
builder.Services.AddSingleton<MeshcomUdpService>();
builder.Services.AddSingleton<DataPersistenceService>();
builder.Services.AddSingleton<SettingsService>();
builder.Services.AddSingleton<LanguageService>();
builder.Services.AddSingleton<ManualService>();
builder.Services.AddSingleton<MySqlMonitorSink>();
builder.Services.AddSingleton<InfluxDbMonitorSink>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.History.LocalTelemetryHistory>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MeshcomWebDesk.Services.History.LocalTelemetryHistory>());
builder.Services.AddSingleton<MeshcomWebDesk.Services.History.MySqlTelemetryHistory>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.History.InfluxTelemetryHistory>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.History.TelemetryHistoryService>();
builder.Services.AddSingleton<DatabaseRetentionService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<DatabaseRetentionService>());
builder.Services.AddSingleton<MonitorSinkService>();
builder.Services.AddSingleton<IMonitorDataSink>(sp => sp.GetRequiredService<MonitorSinkService>());
builder.Services.AddSingleton<DatabaseSetupService>();
builder.Services.AddSingleton<WebhookService>();
builder.Services.AddSingleton<QrzService>();
builder.Services.AddSingleton<MqttService>();
builder.Services.AddSingleton<UpdateCheckService>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.Update.SelfUpdateService>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.Update.DockerUpdateService>();
builder.Services.AddHostedService<MeshcomWebDesk.Services.Update.UpdateHealthService>();
builder.Services.AddSingleton<ElevationService>();
builder.Services.AddSingleton<TelnetService>();
builder.Services.AddSingleton<SerialConsoleService>();
builder.Services.AddSingleton<HmacConsoleService>();
builder.Services.AddSingleton<ConsoleLogService>();
builder.Services.AddSingleton<LogFileService>();
builder.Services.AddSingleton<ConsoleCommandHelperService>();
builder.Services.AddHttpClient("MeshcomGateway").ConfigurePrimaryHttpMessageHandler(
    () => new HttpClientHandler
    {
        AllowAutoRedirect = true,
        // nodes.html is ~560 KB plain, ~70 KB gzipped
        AutomaticDecompression = System.Net.DecompressionMethods.All
    });
builder.Services.AddHttpClient("WeatherApi", c => c.Timeout = TimeSpan.FromSeconds(30))
    .ConfigurePrimaryHttpMessageHandler(
        () => new HttpClientHandler { AllowAutoRedirect = true });
builder.Services.AddSingleton<MeshcomWebDesk.Services.Weather.AwekasProvider>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.Weather.WUndergroundProvider>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.Weather.SimulationProvider>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.AppLicenseService>();
builder.Services.AddSingleton<MeshcomWebDesk.Services.WeatherApiPollingService>();
builder.Services.AddSingleton<GatewayService>();
builder.Services.AddSingleton<NodePresenceService>();
builder.Services.AddSingleton<OperatorNameService>();
builder.Services.AddSingleton<NodeManager>();
builder.Services.AddSingleton<NodeDiscoveryService>();
builder.Services.AddSingleton<RemoteAccessService>();
builder.Services.AddSingleton(sp => new MeshcomWebDesk.Services.Access.AccessService(
    dataPath, sp.GetRequiredService<IDataProtectionProvider>(),
    sp.GetRequiredService<ILogger<MeshcomWebDesk.Services.Access.AccessService>>()));
builder.Services.AddSingleton<NodeConsoleFixService>();
builder.Services.AddSingleton<ConnectionCheckService>();
builder.Services.AddSingleton<CalendarBeaconService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<UpdateCheckService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<GatewayService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<NodePresenceService>());
builder.Services.AddSingleton<IMeshcomSender>(sp => sp.GetRequiredService<MeshcomUdpService>());
builder.Services.AddSingleton<IMeshcomVariableExpander>(sp => sp.GetRequiredService<MeshcomUdpService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MeshcomUdpService>());
builder.Services.AddSingleton<MeshcomWebDesk.Services.Kiss.KissClientService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MeshcomWebDesk.Services.Kiss.KissClientService>());
builder.Services.AddSingleton<MeshcomWebDesk.Services.Kiss.KissHubService>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<MeshcomWebDesk.Services.Kiss.KissHubService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<DataPersistenceService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MqttService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<MeshcomWebDesk.Services.WeatherApiPollingService>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<CalendarBeaconService>());

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        // Default (10) is tuned for low-frequency apps. MeshcomWebDesk pushes frequent
        // UI updates (live chat, telemetry, tab badges), so a slow/throttled client
        // (real network instead of localhost, backgrounded browser tab) can fall behind
        // and exceed the default buffer, desyncing the circuit
        // (client-side "Cannot read properties of null (reading 'removeChild')" crash).
        options.MaxBufferedUnacknowledgedRenderBatches = 100;
    });

var app = builder.Build();

// Break circular dependency: ChatService ← MqttService ← IMeshcomSender ← MeshcomUdpService ← ChatService
var chatService = app.Services.GetRequiredService<ChatService>();
chatService.SetMqttService(app.Services.GetRequiredService<MqttService>());
chatService.SetNodeManager(app.Services.GetRequiredService<NodeManager>());

// Wire the KISS transport into the UDP service for TX routing (avoids a DI cycle).
app.Services.GetRequiredService<MeshcomUdpService>()
   .SetKissTransport(app.Services.GetRequiredService<MeshcomWebDesk.Services.Kiss.KissClientService>());

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

// HTTPS redirect only when the LanHttps profile is active (port 5163).
// In standard HTTP-only mode (Docker, default launch) this must stay off –
// otherwise HTTP requests (e.g. from Home Assistant) get redirected to HTTPS.
if (app.Environment.IsEnvironment("LanHttps"))
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Optional password protection (Settings → Access protection). Before the status-code pages so its 401 stays a 401.
MeshcomWebDesk.Services.Access.AccessEndpoints.UseAccessProtection(app);

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseAntiforgery();

app.MapStaticAssets();
MeshcomWebDesk.Services.Access.AccessEndpoints.MapAccessEndpoints(app);
MeshcomWebDesk.Services.Update.UpdateEndpoints.MapUpdateEndpoints(app);
// Images of the manual (embedded in the assembly, see ManualService)
app.MapGet("/help-img/{name}", (string name, ManualService manual) =>
    manual.OpenImage(name) is { } img
        ? Results.Stream(img.Stream, img.ContentType)
        : Results.NotFound());
// Download of a log file (Settings → Logging). Plain file names inside the log directories only; the access
// protection middleware above covers this path like every other one.
app.MapGet("/api/logs/download", (string? name, LogFileService logs) =>
    logs.OpenRead(name) is { } stream
        ? Results.File(stream, "text/plain; charset=utf-8", Path.GetFileName(name!))
        : Results.NotFound());
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// POST /api/telemetry – accepts a JSON body from external sources (e.g. Home Assistant)
// and writes it to TelemetryFilePath so the TelemetryService can pick it up.
// Protected by an optional X-Api-Key header (configured via TelemetryApiKey).
app.MapPost("/api/telemetry", async (
    HttpContext        ctx,
    IOptionsMonitor<MeshcomSettings> settingsMonitor,
    ILogger<Program>   logger) =>
{
    var s = settingsMonitor.CurrentValue;

    if (!s.TelemetryApiEnabled)
        return Results.NotFound();

    // Option 1: Weather API und HTTP-API schließen sich gegenseitig aus
    if (s.WeatherApi?.Provider != MeshcomWebDesk.Models.WeatherProvider.None)
        return Results.Conflict(new { error = "HTTP-Telemetrie-API ist deaktiviert, solange die Wetter-API aktiv ist." });

    if (!string.IsNullOrWhiteSpace(s.TelemetryApiKey))
    {
        if (!ctx.Request.Headers.TryGetValue("X-Api-Key", out var providedKey)
            || providedKey != s.TelemetryApiKey)
        {
            logger.LogWarning("POST /api/telemetry rejected – invalid or missing X-Api-Key from {Remote}",
                ctx.Connection.RemoteIpAddress);
            return Results.Unauthorized();
        }
    }

    string body;
    using (var reader = new System.IO.StreamReader(ctx.Request.Body))
        body = await reader.ReadToEndAsync();

    try { System.Text.Json.JsonDocument.Parse(body); }
    catch { return Results.BadRequest("Body is not valid JSON."); }

    if (string.IsNullOrWhiteSpace(s.TelemetryFilePath))
        return Results.BadRequest("TelemetryFilePath is not configured.");

    var dir = Path.GetDirectoryName(s.TelemetryFilePath);
    if (!string.IsNullOrWhiteSpace(dir))
        Directory.CreateDirectory(dir);

    await File.WriteAllTextAsync(s.TelemetryFilePath, body, System.Text.Encoding.UTF8);
    logger.LogInformation("Telemetry received via HTTP POST from {Remote} → {Path}",
        ctx.Connection.RemoteIpAddress, s.TelemetryFilePath);

    return Results.Ok(new { written = s.TelemetryFilePath, timestamp = DateTime.UtcNow });
}).DisableAntiforgery();

// Log effective configuration at startup so it is visible in the log file.
// Helpful to verify which settings are actually loaded (appsettings.json vs. env vars).
var startupLog = app.Services.GetRequiredService<ILogger<Program>>();
var cfg        = app.Services.GetRequiredService<IOptions<MeshcomSettings>>().Value;
if (accessResetByEnv)
    startupLog.LogWarning("MESHCOM_RESET_ACCESS is set: access protection was switched off at this start. " +
                          "Remove the variable, otherwise a password set later is wiped at every restart.");
startupLog.LogInformation(
    "MeshCom effective configuration: " +
    "Device={DeviceIp}:{DevicePort}  Listen={ListenIp}:{ListenPort}  " +
    "Callsign={Callsign}  GroupFilter={GroupFilterEnabled}  Groups=[{Groups}]  " +
    "MonitorMax={MonitorMax}  DataPath={DataPath}  LogPath={LogPath}",
    cfg.DeviceIp, cfg.DevicePort,
    cfg.ListenIp, cfg.ListenPort,
    cfg.MyCallsign,
    cfg.GroupFilterEnabled,
    string.Join(", ", cfg.Groups),
    cfg.MonitorMaxMessages,
    cfg.DataPath,
    cfg.LogPath);

// Open the default browser automatically when MeshcomWebDesk is launched directly
// as an executable (double-click or terminal). Skipped when running in Docker,
// as a Windows service, or under systemd – so no browser pops up on headless systems.
// Also skipped in Development mode (Visual Studio handles it via launchSettings.json).
if (!app.Environment.IsDevelopment())
{
    var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
    lifetime.ApplicationStarted.Register(() =>
    {
        bool isDocker     = string.Equals(
            Environment.GetEnvironmentVariable("DOTNET_RUNNING_IN_CONTAINER"),
            "true", StringComparison.OrdinalIgnoreCase);
        bool isWinService = !Environment.UserInteractive && OperatingSystem.IsWindows();
        bool isSystemd    = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("INVOCATION_ID"));

        if (isDocker || isWinService || isSystemd)
        {
            startupLog.LogDebug("Browser auto-open skipped (Docker={Docker}, WinSvc={WinSvc}, Systemd={Systemd})",
                isDocker, isWinService, isSystemd);
            return;
        }

        // Pick the first HTTP address; fall back to whatever is available.
        // Replace 0.0.0.0 (bind-all) with localhost for browser navigation.
        var url = app.Services
            .GetService<IServer>()
            ?.Features.Get<IServerAddressesFeature>()
            ?.Addresses
            .OrderBy(a => a.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
            .FirstOrDefault();

        if (string.IsNullOrEmpty(url)) return;

        url = url.Replace("0.0.0.0", "localhost", StringComparison.Ordinal)
                 .Replace("[::]",     "localhost", StringComparison.Ordinal);

        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            startupLog.LogInformation("Browser opened at {Url}", url);
        }
        catch (Exception ex)
        {
            startupLog.LogWarning(ex, "Could not open browser at {Url}", url);
        }
    });
}

app.Run();
