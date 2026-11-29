using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Tests.Common.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdPlatform" /> that expects <c>steamcmd.sh</c> from a <c>.tar.gz</c> on every OS, so tests don't
/// depend on the host. The hint is set, like on Linux.
/// </summary>
public sealed class FakeSteamCmdPlatform : ISteamCmdPlatform
{
    /// <summary>
    /// The hint the fake reports.
    /// </summary>
    public const string Hint = "Install the 32-bit libraries.";

    /// <inheritdoc />
    public string ExecutableName => "steamcmd.sh";

    /// <inheritdoc />
    public Uri ArchiveUri { get; init; } = new("https://steamcmd.invalid/steamcmd_test.tar.gz");

    /// <inheritdoc />
    public string? MissingLibraryHint { get; init; } = Hint;
}