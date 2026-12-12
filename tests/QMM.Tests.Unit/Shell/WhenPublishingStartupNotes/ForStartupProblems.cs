using NSubstitute;

using QMM.App.Shell.Services;
using QMM.Core.Logging.Abstractions;
using QMM.Core.Logging.Models;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.Settings.Services;
using QMM.Tests.Common.Threading.Services;

namespace QMM.Tests.Unit.Shell.WhenPublishingStartupNotes;

public class ForStartupProblems
{
    private static StatusNotes Publish(SettingsFileReadResult? settings, LogTarget target, params string[] rejectedOverrides)
    {
        var rejected = new RejectedSettingOverrides();
        rejected.Report(rejectedOverrides);
        var settingsFile = Substitute.For<ISettingsFileReader>();
        settingsFile.LastResult.Returns(settings);
        var session = Substitute.For<ILogSession>();
        session.Target.Returns(target);
        var notes = new StatusNotes(new ImmediateUiDispatcher());

        new StartupStatusNotes(settingsFile, rejected, session, notes).Publish();
        return notes;
    }

    [Test]
    public async Task ShowsTheSettingsAndLogFolderProblems()
    {
        var notes = Publish(
            new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Corrupt, "settings.json is corrupt"),
            new LogTarget("logs", LogTargetStatus.Fallback, "Log folder can't be written"));

        await Assert.That(notes.Notes)
            .IsEquivalentTo(["settings.json is corrupt", "Log folder can't be written"]);
    }

    [Test]
    public async Task ShowsTheRejectedSettingOverrides()
    {
        var notes = Publish(
            new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Loaded, null),
            new LogTarget("logs", LogTargetStatus.Configured, null),
            "Ignored the argument --LogRetentionDays: \"abc\" isn't a valid value for LogRetentionDays.");

        await Assert.That(notes.Notes)
            .IsEquivalentTo(["Ignored the argument --LogRetentionDays: \"abc\" isn't a valid value for LogRetentionDays."]);
    }

    [Test]
    public async Task ShowsNothingWhenAllIsWell()
    {
        var notes = Publish(
            new SettingsFileReadResult(new SettingsFile(), SettingsFileStatus.Loaded, null),
            new LogTarget("logs", LogTargetStatus.Configured, null));

        await Assert.That(notes.Notes).IsEmpty();
    }

    [Test]
    public async Task ShowsNothingWhenSettingsWereNeverRead()
    {
        var notes = Publish(null, new LogTarget("logs", LogTargetStatus.Configured, null));

        await Assert.That(notes.Notes).IsEmpty();
    }
}