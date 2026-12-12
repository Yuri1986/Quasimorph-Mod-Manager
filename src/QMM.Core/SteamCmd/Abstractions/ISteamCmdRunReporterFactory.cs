namespace QMM.Core.SteamCmd.Abstractions;

/// <summary>
/// Creates the progress text of one SteamCMD download.
/// </summary>
public interface ISteamCmdRunReporterFactory
{
    /// <summary>
    /// A new reporter for one download of <paramref name="requested" /> (all items asked for, in order), which reports
    /// its texts to <paramref name="progress" />.
    /// </summary>
    ISteamCmdRunReporter Create(IProgress<string>? progress, IReadOnlyList<ulong> requested);
}