namespace QMM.Core.SteamCmd.Models;

/// <summary>
/// Why SteamCMD couldn't be installed or run, in words for the user.
/// </summary>
/// <param name="Message">What went wrong.</param>
/// <param name="Hint">What the user can do about it (for example the Linux 32-bit libraries), if known.</param>
public sealed record SteamCmdProblem(string Message, string? Hint = null)
{
    /// <summary>
    /// The message followed by the hint, for a single text block.
    /// </summary>
    public string FullText => Hint is null ? Message : $"{Message} {Hint}";
}