using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.DesktopIntegration.ViewModels;
using QMM.Core.DesktopIntegration.Models;
using QMM.Tests.Common.DesktopIntegration.Services;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.DesktopIntegration.WhenChangingDesktopIntegration;

public class ForSwitches
{
    private readonly FakeDesktopIntegration _integration = new() { IsAvailable = true };
    private readonly RecordingDialogService _dialogs = new();

    [Test]
    public async Task TheSwitchesShowTheEntriesThatExist()
    {
        _integration.State = new DesktopIntegrationState(MenuEntry: false, DesktopShortcut: true);

        var switches = await CreateAsync();

        await Assert.That(switches.MenuEntry).IsFalse();
        await Assert.That(switches.DesktopShortcut).IsTrue();
        await Assert.That(switches.ChangeCount).IsEqualTo(0);
    }

    [Test]
    public async Task WithoutEntries_TheProposalIsTheMenuEntryOnly()
    {
        var switches = await CreateAsync();

        switches.ProposeDefaults();

        await Assert.That(switches.MenuEntry).IsTrue();
        await Assert.That(switches.DesktopShortcut).IsFalse();
        await Assert.That(switches.ChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithEntries_TheProposalKeepsThem()
    {
        _integration.State = new DesktopIntegrationState(MenuEntry: false, DesktopShortcut: true);
        var switches = await CreateAsync();

        switches.ProposeDefaults();

        await Assert.That(switches.MenuEntry).IsFalse();
        await Assert.That(switches.DesktopShortcut).IsTrue();
    }

    [Test]
    public async Task ApplyCreatesWhatTheSwitchesAskFor_AndClearsTheChangeCount()
    {
        var switches = await CreateAsync();
        switches.MenuEntry = true;
        switches.DesktopShortcut = true;

        var applied = await switches.ApplyAsync();

        await Assert.That(applied).IsTrue();
        await Assert.That(_integration.Applied).IsEquivalentTo([new DesktopIntegrationState(true, true)]);
        await Assert.That(switches.ChangeCount).IsEqualTo(0);
    }

    [Test]
    public async Task WithoutChanges_ApplyTouchesNothing()
    {
        var applied = await (await CreateAsync()).ApplyAsync();

        await Assert.That(applied).IsTrue();
        await Assert.That(_integration.Applied).IsEmpty();
    }

    [Test]
    public async Task WhenUnavailable_NothingIsAppliedEvenIfSwitched()
    {
        _integration.IsAvailable = false;
        var switches = await CreateAsync();
        switches.MenuEntry = true;

        await Assert.That(await switches.ApplyAsync()).IsTrue();
        await Assert.That(switches.IsAvailable).IsFalse();
        await Assert.That(_integration.Applied).IsEmpty();
    }

    [Test]
    public async Task AFailureIsShown_AndTheChangeStaysPending()
    {
        _integration.Failure = new IOException("There is no desktop folder (/home/u/Desktop).");
        var switches = await CreateAsync();
        switches.DesktopShortcut = true;

        var applied = await switches.ApplyAsync();

        await Assert.That(applied).IsFalse();
        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo("Can't change the desktop entries");
        await Assert.That(_dialogs.Shown.Single().Message).Contains("no desktop folder");
        await Assert.That(switches.ChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task BeforeLoading_BothSwitchesAreOff()
    {
        _integration.State = new DesktopIntegrationState(MenuEntry: true, DesktopShortcut: true);

        var switches = new DesktopIntegrationViewModel(_integration, _dialogs, NullLogger<DesktopIntegrationViewModel>.Instance);

        await Assert.That(switches.MenuEntry).IsFalse();
        await Assert.That(switches.DesktopShortcut).IsFalse();
    }

    private async Task<DesktopIntegrationViewModel> CreateAsync()
    {
        var switches = new DesktopIntegrationViewModel(_integration, _dialogs, NullLogger<DesktopIntegrationViewModel>.Instance);
        await switches.LoadAsync();
        return switches;
    }
}