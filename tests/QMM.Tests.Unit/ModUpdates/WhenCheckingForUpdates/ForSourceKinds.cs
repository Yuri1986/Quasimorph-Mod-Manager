using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.Core.Library.Models;
using QMM.Core.ModUpdates.Abstractions;
using QMM.Core.ModUpdates.Models;
using QMM.Core.ModUpdates.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.ModUpdates.WhenCheckingForUpdates;

/// <summary>
/// The check over scripted per-kind checkers: it asks each kind in turn and compares what they found.
/// </summary>
public class ForSourceKinds
{
    private static readonly DateTimeOffset Baseline = new(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly LibraryFixture _fixture = new();
    private readonly IModSourceUpdateChecker _first = Substitute.For<IModSourceUpdateChecker>();
    private readonly IModSourceUpdateChecker _second = Substitute.For<IModSourceUpdateChecker>();
    private readonly ModUpdateChecker _checker;

    public ForSourceKinds()
    {
        _checker = new ModUpdateChecker(
            [_first, _second],
            new ModVersionComparer(),
            new FixedAppDataLocation(Path.GetTempPath()),
            NullLogger<ModUpdateChecker>.Instance);
    }

    private InstalledMod Mod(string folder, bool pinned = false)
    {
        var source = new GitHubModSource("owner", folder, "*.zip", "v1", Baseline, false, pinned);
        return _fixture.Mod(folder, folder, source);
    }

    [Test]
    public async Task EachKind_IsAskedInTurn_WithAllModsAndOneState()
    {
        IReadOnlyList<InstalledMod> mods = [Mod("A"), Mod("B")];

        await _checker.CheckAsync(mods);

        Received.InOrder(() =>
        {
            _first.CheckAsync(mods, Arg.Any<ModUpdateCheckState>(), Arg.Any<CancellationToken>());
            _second.CheckAsync(mods, Arg.Any<ModUpdateCheckState>(), Arg.Any<CancellationToken>());
        });
        var states = _first.ReceivedCalls().Concat(_second.ReceivedCalls()).Select(call => call.GetArguments()[1]).Distinct().ToList();
        await Assert.That(states.Count).IsEqualTo(1);
    }

    [Test]
    public async Task WhatTheKindsRecord_IsCompared_AndOnlyNewerVersionsOfUnpinnedModsAreOffered()
    {
        var outdated = Mod("Outdated");
        var pinned = Mod("Pinned", pinned: true);
        var current = Mod("Current");
        var newer = new RemoteModVersion(RemoteModVersionKind.Available, Baseline.AddDays(1), "v2");
        _first.CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Do<ModUpdateCheckState>(state =>
        {
            state.Answer("Outdated", newer, "Outdated title");
            state.Answer("Pinned", newer);
        }), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
        _second.CheckAsync(Arg.Any<IReadOnlyList<InstalledMod>>(), Arg.Do<ModUpdateCheckState>(state =>
        {
            state.Answer("Current", new RemoteModVersion(RemoteModVersionKind.Available, Baseline, "v1"));
            state.Fail("Other: down");
        }), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

        var result = await _checker.CheckAsync([outdated, pinned, current]);

        await Assert.That(result.Updates.Select(update => update.Mod)).IsEquivalentTo([outdated]);
        await Assert.That(result.Updates.Single().Title).IsEqualTo("Outdated title");
        await Assert.That(result.Versions.Keys).IsEquivalentTo(["Outdated", "Pinned", "Current"]);
        await Assert.That(result.Errors).IsEquivalentTo(["Other: down"]);
    }
}