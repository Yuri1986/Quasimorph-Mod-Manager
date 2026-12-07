using Microsoft.Extensions.DependencyInjection;

using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;
using QMM.Tests.Common.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenCreatingSettingEditors;

public sealed class ForEditorSet : IDisposable
{
    private readonly SettingsFormFixture _fixture = new();

    public void Dispose() => _fixture.Dispose();

    public static IEnumerable<Func<string>> Sets() => [() => "All", () => "Wizard"];

    [Test]
    [MethodDataSource(nameof(Sets))]
    public async Task TheNamedEditors_AreTheEditorsOfTheirSettings(string set)
    {
        var editors = Create(set);

        await Assert.That(editors.GameFolder).IsSameReferenceAs(Single(editors, SettingKey.GameFolder));
        await Assert.That(editors.ModsFolder).IsSameReferenceAs(Single(editors, SettingKey.ModsFolder));
        await Assert.That(editors.GameDataFolder).IsSameReferenceAs(Single(editors, SettingKey.GameDataFolder));
        await Assert.That(editors.SteamCmdFolder).IsSameReferenceAs(Single(editors, SettingKey.SteamCmdFolder));
        await Assert.That(editors.Accent).IsSameReferenceAs(Single(editors, SettingKey.Accent));
        await Assert.That(editors.Theme).IsSameReferenceAs(Single(editors, SettingKey.Theme));
    }

    [Test]
    [MethodDataSource(nameof(Sets))]
    public async Task TheFolders_AreEveryFolderEditor(string set)
    {
        var editors = Create(set);

        await Assert.That(editors.Folders.Cast<SettingEditorViewModel>())
            .IsEquivalentTo(editors.All.Where(editor => editor is FolderSettingViewModel));
    }

    [Test]
    public async Task OnlyTextBoxes_ValidateOnPause()
    {
        var editors = Create("All");

        foreach (var editor in editors.All)
        {
            await Assert.That(editor.ValidatesOnPause).IsEqualTo(editor is TextSettingViewModel).Because(editor.Key.ToString());
        }
    }

    private static SettingEditorViewModel Single(SettingEditorSet editors, SettingKey key) =>
        editors.All.Single(editor => editor.Key == key);

    private SettingEditorSet Create(string set)
    {
        var factory = _fixture.Services.GetRequiredService<ISettingEditorFactory>();
        return set == "All" ? factory.CreateAll() : factory.CreateWizardEditors();
    }
}