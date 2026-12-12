using QMM.Core.SteamCmd.Abstractions;

namespace QMM.Core.SteamCmd.Services;

/// <summary>
/// <see cref="ISteamCmdRunReporterFactory" />: a new <see cref="SteamCmdRunReporter" /> per download, because each one
/// remembers its batch and the stage it reported last.
/// </summary>
public sealed class SteamCmdRunReporterFactory : ISteamCmdRunReporterFactory
{
    private readonly ISteamCmdOutputParser _parser;

    public SteamCmdRunReporterFactory(ISteamCmdOutputParser parser)
    {
        ArgumentNullException.ThrowIfNull(parser);
        _parser = parser;
    }

    /// <inheritdoc />
    public ISteamCmdRunReporter Create(IProgress<string>? progress, IReadOnlyList<ulong> requested) =>
        new SteamCmdRunReporter(progress, _parser, requested);
}