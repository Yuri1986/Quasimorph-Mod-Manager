using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.SteamCmd.WhenReportingSteamCmdRuns;

/// <summary>
/// A reporter from the real factory and parser, whose texts are collected in <see cref="Reports" />.
/// </summary>
public abstract class SteamCmdRunReporterTestBase
{
    protected const ulong Item = 3836086814;
    protected const ulong Other = 1000000002;

    protected List<string> Reports { get; } = [];

    protected ISteamCmdRunReporter CreateReporter(params ulong[] requested) =>
        new SteamCmdRunReporterFactory(new SteamCmdOutputParser())
            .Create(new SynchronousProgress<string>(Reports.Add), requested);
}