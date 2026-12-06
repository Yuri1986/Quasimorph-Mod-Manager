using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.Shell.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Core.Storage.Exceptions;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Shell.WhenSizingPanes;

/// <summary>
/// Spec "Library view", resizable panes: the saved shares are read from <c>settings.json</c> at startup.
/// </summary>
public class ForSavedLayout
{
    private readonly InMemorySettingsStore _settings = new();

    private PaneLayoutViewModel Panes() => new(_settings, NullLogger<PaneLayoutViewModel>.Instance);

    [Test]
    public async Task NothingSaved_UsesTheDefaults()
    {
        var panes = Panes();

        await panes.LoadAsync();

        await Assert.That(panes.DetailsShare).IsEqualTo(PaneLayoutViewModel.DefaultDetailsShare);
        await Assert.That(panes.InactiveShare).IsEqualTo(PaneLayoutViewModel.DefaultInactiveShare);
    }

    [Test]
    public async Task SavedShares_AreUsed()
    {
        _settings.Current = new SettingsFile { PaneLayout = new PaneLayout { DetailsShare = 0.4, InactiveShare = 0.3 } };
        var panes = Panes();

        await panes.LoadAsync();

        await Assert.That(panes.DetailsShare).IsEqualTo(0.4);
        await Assert.That(panes.InactiveShare).IsEqualTo(0.3);
    }

    [Test]
    [Arguments(0.0)]
    [Arguments(0.01)]
    [Arguments(0.99)]
    [Arguments(-1.0)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task OutOfRangeShare_FallsBackToTheDefault(double share)
    {
        _settings.Current = new SettingsFile { PaneLayout = new PaneLayout { DetailsShare = share, InactiveShare = 0.5 } };
        var panes = Panes();

        await panes.LoadAsync();

        await Assert.That(panes.DetailsShare).IsEqualTo(PaneLayoutViewModel.DefaultDetailsShare);
        await Assert.That(panes.InactiveShare).IsEqualTo(0.5);
    }

    [Test]
    public async Task UnreadableFile_KeepsTheDefaults()
    {
        _settings.Failure = new IOException("locked");
        var panes = Panes();

        await panes.LoadAsync();

        await Assert.That(panes.DetailsShare).IsEqualTo(PaneLayoutViewModel.DefaultDetailsShare);
        await Assert.That(panes.InactiveShare).IsEqualTo(PaneLayoutViewModel.DefaultInactiveShare);
    }

    [Test]
    public async Task FileFromNewerQmm_KeepsTheDefaults()
    {
        _settings.Failure = new JsonFileVersionTooNewException("settings.json", 99, 1);
        var panes = Panes();

        await panes.LoadAsync();

        await Assert.That(panes.DetailsShare).IsEqualTo(PaneLayoutViewModel.DefaultDetailsShare);
    }
}