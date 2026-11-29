using Microsoft.Extensions.Logging.Abstractions;

using NSubstitute;

using QMM.App.Setup.Services;
using QMM.Core.Operations.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Setup.Services;

namespace QMM.Tests.Unit.Setup.WhenStartingApp;

public class ForFirstRunCheck
{
    private readonly IOperationPreflight _preflight = Substitute.For<IOperationPreflight>();
    private readonly ISettingsFileReader _reader = Substitute.For<ISettingsFileReader>();
    private readonly RecordingWizardOpener _wizard = new();

    private Task Run(SettingsFileStatus status, params SettingValidationResult[] invalid)
    {
        _reader.LastResult.Returns(new SettingsFileReadResult(new SettingsFile(), status, null));
        _preflight.CheckRequiredSettings().Returns(invalid);
        return new FirstRunCheck(_preflight, _reader, _wizard, NullLogger<FirstRunCheck>.Instance).RunAsync();
    }

    [Test]
    public async Task WithoutSettingsFile_OpensTheWizard()
    {
        await Run(SettingsFileStatus.Missing);

        await Assert.That(_wizard.OpenCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithAnInvalidRequiredSetting_OpensTheWizard()
    {
        await Run(SettingsFileStatus.Loaded, new SettingValidationResult(SettingKey.GameFolder, false, "not set", null));

        await Assert.That(_wizard.OpenCount).IsEqualTo(1);
    }

    [Test]
    public async Task WithValidSettings_DoesNothing()
    {
        await Run(SettingsFileStatus.Loaded);

        await Assert.That(_wizard.OpenCount).IsEqualTo(0);
    }
}