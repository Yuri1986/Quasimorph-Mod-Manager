using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdPlatform" /> that expects <c>steamcmd.sh</c> on every OS, so tests don't depend on the host.
/// </summary>
public sealed class FakeSteamCmdPlatform : ISteamCmdPlatform
{
    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";
}