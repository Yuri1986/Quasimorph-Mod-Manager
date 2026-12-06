using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.GameLaunch.Services;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.GameLaunch;

/// <summary>
/// A <see cref="GameLauncher" /> with substitute settings, default command and process runner.
/// </summary>
public abstract class GameLauncherTestBase
{
    protected GameLauncherTestBase()
    {
        Settings.CurrentValue.Returns(Current);
    }

    protected static string GameFolder { get; } = Path.Combine(Path.GetTempPath(), "qmm-launch", "Quasimorph");

    protected QmmSettings Current { get; } = new() { GameFolder = GameFolder };

    protected IOptionsMonitor<QmmSettings> Settings { get; } = Substitute.For<IOptionsMonitor<QmmSettings>>();

    protected IDefaultLaunchCommandProvider Defaults { get; } = Substitute.For<IDefaultLaunchCommandProvider>();

    protected IProcessRunner Runner { get; } = Substitute.For<IProcessRunner>();

    protected ProcessRequest? Started { get; private set; }

    protected FakeTimeProvider Time { get; } = new();

    protected static TimeSpan EarlyExitWait { get; } = TimeSpan.FromMilliseconds(200);

    protected GameLauncher CreateLauncher() =>
        new(
            Settings,
            new LaunchCommandParser(),
            Defaults,
            Runner,
            new GameLaunchOptions(EarlyExitWait),
            Time,
            NullLogger<GameLauncher>.Instance);

    /// <summary>
    /// Makes the runner return <paramref name="result" /> and remember the request.
    /// </summary>
    protected void RunnerReturns(Task<int> result) =>
        Runner.RunAsync(Arg.Any<ProcessRequest>(), Arg.Any<Action<ProcessOutputLine>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                Started = call.Arg<ProcessRequest>();
                return result;
            });
}