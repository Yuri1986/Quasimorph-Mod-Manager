// Throwaway F28 spike: prints its install state, or updates itself from a local Velopack feed.
// Usage: VelopackSpike info | VelopackSpike update <feed folder>
using System.Reflection;

using Velopack;
using Velopack.Sources;

var log = Path.Combine(Path.GetTempPath(), "velopack-spike-hooks.log");
VelopackApp.Build()
    .OnFirstRun(v => File.AppendAllText(log, $"first-run {v}{Environment.NewLine}"))
    .OnRestarted(v => File.AppendAllText(log, $"restarted {v}{Environment.NewLine}"))
    .OnAfterUpdateFastCallback(v => File.AppendAllText(log, $"after-update {v}{Environment.NewLine}"))
    .Run();

var informational = Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
var command = args.Length > 0 ? args[0] : "info";
var feed = args.Length > 1 ? args[1] : Path.GetTempPath();
var manager = new UpdateManager(new SimpleFileSource(new DirectoryInfo(feed)));

if (command == "info")
{
    Console.WriteLine($"assembly={informational}");
    Console.WriteLine($"installed={manager.IsInstalled} portable={manager.IsPortable} version={manager.CurrentVersion} channel={manager.Channel} appId={manager.AppId}");
    Console.WriteLine($"exe={Environment.ProcessPath}");
    return 0;
}

var update = await manager.CheckForUpdatesAsync();
if (update is null)
{
    Console.WriteLine("no update found");
    return 3;
}

Console.WriteLine($"update found: {update.TargetFullRelease.Version}, deltas: {update.DeltasToTarget.Length}");
await manager.DownloadUpdatesAsync(update, p => Console.WriteLine($"download {p}%"));
Console.WriteLine("applying and exiting");
manager.WaitExitThenApplyUpdates(update.TargetFullRelease, silent: true, restart: true, restartArgs: ["info"]);
return 0;
