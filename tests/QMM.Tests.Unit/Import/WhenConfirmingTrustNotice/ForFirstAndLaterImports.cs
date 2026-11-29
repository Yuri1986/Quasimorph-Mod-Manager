using System.Runtime.CompilerServices;

using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Import.Services;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Dialogs.Services;

namespace QMM.Tests.Unit.Import.WhenConfirmingTrustNotice;

/// <summary>
/// Spec "From GitHub", trust notice: shown once, before the first archive or GitHub install.
/// </summary>
public class ForFirstAndLaterImports
{
    private readonly ISettingsStore _settings = Substitute.For<ISettingsStore>();
    private readonly RecordingDialogService _dialogs = new();
    private readonly StrongBox<SettingsFile> _file = new(new SettingsFile());

    public ForFirstAndLaterImports()
    {
        _settings.LoadAsync(Arg.Any<CancellationToken>()).Returns(_ => _file.Value!);
        _settings.UpdateAsync(Arg.Any<Func<SettingsFile, SettingsFile>>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                _file.Value = call.Arg<Func<SettingsFile, SettingsFile>>()(_file.Value!);
                return Task.CompletedTask;
            });
    }

    private SettingsTrustNotice Notice() => new(_settings, _dialogs, NullLogger<SettingsTrustNotice>.Instance);

    [Test]
    public async Task FirstTime_AsksAndRemembersTheConfirmation()
    {
        _dialogs.Answer(true);

        var proceed = await Notice().AcknowledgeAsync();

        await Assert.That(proceed).IsTrue();
        await Assert.That(_dialogs.Shown.Single().Title).IsEqualTo(SettingsTrustNotice.DialogTitle);
        await Assert.That(_dialogs.Shown.Single().Message).Contains("Install mods only from sources you trust");
        await Assert.That(_file.Value!.TrustNoticeAcknowledged).IsTrue();
    }

    [Test]
    public async Task AfterConfirming_ItIsNotShownAgain()
    {
        _file.Value = new SettingsFile { TrustNoticeAcknowledged = true };

        var proceed = await Notice().AcknowledgeAsync();

        await Assert.That(proceed).IsTrue();
        await Assert.That(_dialogs.Shown).IsEmpty();
    }

    [Test]
    public async Task Cancelling_StopsTheImport_AndAsksAgainNextTime()
    {
        _dialogs.Answer(false);

        var proceed = await Notice().AcknowledgeAsync();

        await Assert.That(proceed).IsFalse();
        await Assert.That(_file.Value!.TrustNoticeAcknowledged).IsNull();
    }
}