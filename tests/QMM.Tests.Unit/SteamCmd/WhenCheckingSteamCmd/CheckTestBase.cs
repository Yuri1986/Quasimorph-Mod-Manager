using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.SteamCmd.WhenCheckingSteamCmd;

/// <summary>
/// A SteamCMD folder holding <c>steamcmd.sh</c>, checked with the real health checker.
/// </summary>
public abstract class CheckTestBase : SteamCmdTestBase
{
    protected CheckTestBase()
    {
        FileSystem.Directory.CreateDirectory(Folder);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(Folder, "steamcmd.sh"), "#!/bin/bash");
    }

    protected Task<SteamCmdCheckResult> CheckAsync(string? folder = null) =>
        CreateHealthChecker().CheckAsync(folder ?? Folder, CancellationToken.None);
}