using Microsoft.Extensions.DependencyInjection;

using QMM.App.Settings.Abstractions;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenValidatingSettingsDraft;

public sealed class ForSettingsDraftValidator : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    [Test]
    public async Task TheDraftHoldsEveryValueThatParses_AndTheBaselineIsUntouched()
    {
        var editors = _fixture.Services.GetRequiredService<ISettingEditorFactory>().CreateAll();
        var baseline = new QmmSettings { LogRetentionDays = 7 };
        foreach (var editor in editors.All)
        {
            editor.Load(baseline);
        }

        Text(editors.All, SettingKey.LogRetentionDays).Text = "30";
        Text(editors.All, SettingKey.LogFileSizeLimitBytes).Text = "many";

        var draft = Validator().Validate(baseline, editors);

        await Assert.That(draft.LogRetentionDays).IsEqualTo(30);
        await Assert.That(baseline.LogRetentionDays).IsEqualTo(7);
        var size = Text(editors.All, SettingKey.LogFileSizeLimitBytes);
        await Assert.That(size.HasParseError).IsTrue();
        await Assert.That(size.Reason).IsEqualTo("Log file size limit (kB): enter a whole number");
        await Assert.That(editors.GameFolder.IsValid).IsFalse();
        await Assert.That(editors.GameFolder.Reason).IsEqualTo("Game folder: not set");
    }

    [Test]
    public async Task TheModsBoxHint_IsDerivedFromTheGameFolder()
    {
        var game = _fixture.CreateGameFolder();
        var editors = _fixture.Services.GetRequiredService<ISettingEditorFactory>().CreateWizardEditors();
        var baseline = new QmmSettings();
        foreach (var editor in editors.All)
        {
            editor.Load(baseline);
        }

        Validator().Validate(baseline, editors);
        var withoutGame = editors.ModsFolder.Placeholder;
        editors.GameFolder.Text = game;
        Validator().Validate(baseline, editors);

        await Assert.That(withoutGame).IsEqualTo("Default: <game folder>/mods");
        await Assert.That(editors.ModsFolder.Placeholder).IsEqualTo($"Default: {_fixture.FileSystem.Path.Combine(game, "mods")}");
    }

    private static TextSettingViewModel Text(IEnumerable<SettingEditorViewModel> editors, SettingKey key) =>
        (TextSettingViewModel)editors.Single(editor => editor.Key == key);

    private ISettingsDraftValidator Validator() => _fixture.Services.GetRequiredService<ISettingsDraftValidator>();
}