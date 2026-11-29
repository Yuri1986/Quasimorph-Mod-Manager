using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenDownloadingSteamCmd;

public sealed class FromSettingsWindow : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task TheSteamCmdBoxBecomesValid()
    {
        var window = _fixture.CreateSettingsWindow();
        var folder = (FolderSettingViewModel)window.Editors.Single(editor => editor.Key == SettingKey.SteamCmdFolder);
        var before = folder.IsValid;

        await window.SteamCmdDownload.DownloadCommand.ExecuteAsync(null);

        await Assert.That(before).IsFalse();
        await Assert.That(folder.IsValid).IsTrue();
        await Assert.That(_fixture.SteamCmd.Folders.Single()).IsEqualTo(folder.Text);
    }
}