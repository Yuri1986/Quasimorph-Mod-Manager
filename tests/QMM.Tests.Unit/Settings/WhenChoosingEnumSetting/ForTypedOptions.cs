using QMM.App.Settings.Models;
using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings.WhenChoosingEnumSetting;

/// <summary>
/// A choice editor carries its enum values in its options: it reads, applies and writes them without parsing names.
/// </summary>
public class ForTypedOptions
{
    private static EnumChoiceSettingViewModel<ThemeSetting> Editor() => new(
        SettingKey.Theme,
        "Theme",
        [new EnumChoiceOption<ThemeSetting>(ThemeSetting.Dark, "Night"), new EnumChoiceOption<ThemeSetting>(ThemeSetting.Light, "Day")],
        new ChoiceSettingAccessor<ThemeSetting>(s => s.Theme, (s, value) => s.Theme = value, (f, value) => f with { Theme = value }));

    [Test]
    public async Task TheStoredValue_SelectsItsOption_AndTheChosenOneIsApplied()
    {
        var editor = Editor();
        editor.Load(new QmmSettings { Theme = ThemeSetting.Light });

        await Assert.That(editor.SelectedOption!.Label).IsEqualTo("Day");

        editor.SelectedOption = editor.Choices[0];
        var draft = new QmmSettings { Theme = ThemeSetting.Light };

        await Assert.That(editor.ApplyTo(draft)).IsNull();
        await Assert.That(draft.Theme).IsEqualTo(ThemeSetting.Dark);
        await Assert.That(editor.CaptureWrite()(new SettingsFile()).Theme).IsEqualTo(ThemeSetting.Dark);
        await Assert.That(editor.IsChanged).IsTrue();
    }

    [Test]
    public async Task AnOptionOfAnotherSetting_CountsAsNoChoice()
    {
        var editor = Editor();
        editor.Load(new QmmSettings { Theme = ThemeSetting.Dark });

        editor.SelectedOption = new EnumChoiceOption<AccentSetting>(AccentSetting.Teal, "Teal");

        await Assert.That(editor.SelectedValue).IsNull();
        await Assert.That(editor.ApplyTo(new QmmSettings())).IsEqualTo("Theme: choose a value");
    }
}