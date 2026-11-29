using Microsoft.Extensions.Options;

using NSubstitute;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Operations.Services;
using QMM.Core.Processes.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Operations;

/// <summary>
/// A preflight over the real catalogue with substitute validators, game detector and settings. Every setting is valid
/// and the game isn't running unless a test says otherwise.
/// </summary>
public abstract class OperationsTestBase
{
    private readonly Dictionary<SettingKey, string> _invalid = [];

    protected OperationsTestBase()
    {
        Settings.CurrentValue.Returns(Current);
        Validation.Validate(Arg.Any<QmmSettings>(), Arg.Any<SettingKey[]>())
            .Returns(call => Results(call.ArgAt<SettingKey[]>(1)));
        Validation.Validate(Arg.Any<SettingKey[]>())
            .Returns(call => Results(call.ArgAt<SettingKey[]>(0)));
        Validation.GetDisplayName(Arg.Any<SettingKey>()).Returns(call => $"Name of {call.Arg<SettingKey>()}");
        Preflight = new OperationPreflight(Catalogue, Validation, GameDetector, Settings);
    }

    protected QmmSettings Current { get; } = new() { GameProcessNames = ["Quasimorph.exe"] };

    protected IOptionsMonitor<QmmSettings> Settings { get; } = Substitute.For<IOptionsMonitor<QmmSettings>>();

    protected ISettingsValidationService Validation { get; } = Substitute.For<ISettingsValidationService>();

    protected IGameProcessDetector GameDetector { get; } = Substitute.For<IGameProcessDetector>();

    protected OperationRequirementsCatalogue Catalogue { get; } = new();

    protected OperationPreflight Preflight { get; }

    /// <summary>
    /// Makes <paramref name="key" /> invalid with <paramref name="reason" />.
    /// </summary>
    protected void Invalidate(SettingKey key, string reason) => _invalid[key] = reason;

    /// <summary>
    /// Makes every setting valid again.
    /// </summary>
    protected void CreateValidSetup() => _invalid.Clear();

    /// <summary>
    /// Makes the detector find the game running as <paramref name="name" />.
    /// </summary>
    protected void StartGame(string name = "Quasimorph.exe") =>
        GameDetector.FindRunningGameAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new RunningProcessInfo(4242, name));

    private List<SettingValidationResult> Results(SettingKey[] keys) =>
    [
        .. keys.Distinct().Select(key => _invalid.TryGetValue(key, out var reason)
            ? new SettingValidationResult(key, false, reason, null)
            : new SettingValidationResult(key, true, null, null)),
    ];
}