using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using NSubstitute;

using QMM.Core.GameLaunch.Abstractions;
using QMM.Core.GameLaunch.Models;
using QMM.Core.GameLaunch.Services;
using QMM.Core.Processes.Models;
using QMM.Core.Processes.Services;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Processes.Services;

namespace QMM.Tests.Unit.GameLaunch;

/// <summary>
/// A <see cref="GameLauncher" /> with substitute settings, default command and process starter.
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

    protected FakeProcessStarter Starter { get; } = new();

    protected ProcessRequest? Started => Starter.Requests.Count > 0 ? Starter.Requests[^1] : null;

    protected FakeTimeProvider Time { get; } = new();

    protected static TimeSpan EarlyExitWait { get; } = TimeSpan.FromMilliseconds(200);

    protected GameLauncher CreateLauncher() =>
        new(
            Settings,
            new LaunchCommandParser(),
            Defaults,
            new EarlyExitWatcher(Starter, Time),
            new GameLaunchOptions(EarlyExitWait),
            NullLogger<GameLauncher>.Instance);

}