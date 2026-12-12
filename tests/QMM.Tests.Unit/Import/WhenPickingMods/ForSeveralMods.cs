using QMM.App.Import.ViewModels;
using QMM.Core.Import.Models;
using QMM.Core.Library.Models;

namespace QMM.Tests.Unit.Import.WhenPickingMods;

/// <summary>
/// Spec "From archive": several mod roots → a list with checkboxes (acceptance test 22).
/// </summary>
public class ForSeveralMods
{
    private static FoundModRoot Valid(string name, string relativePath) =>
        new(relativePath, relativePath, new ManifestReadResult(ManifestStatus.Valid, new ModManifest(name, [], []), null));

    private static readonly FoundModRoot Broken =
        new("Broken", "Broken", new ManifestReadResult(ManifestStatus.Invalid, null, "UniqueModName is missing"));

    private static ModRootPickerViewModel Picker() =>
        new("Pack.zip", [Valid("ModA", "Pack/ModA"), Broken, Valid("ModB", "Pack/ModB")]);

    [Test]
    public async Task EveryValidModStartsSelected_AndInvalidOnesCantBeSelected()
    {
        var picker = Picker();

        await Assert.That(picker.Message).IsEqualTo("Pack.zip holds 3 mods. Choose the ones to install.");
        await Assert.That(picker.Choices.Select(choice => (choice.Name, choice.RelativePath, choice.IsSelected, choice.IsSelectable)))
            .IsEquivalentTo([("ModA", "Pack/ModA", true, true), ("Invalid manifest", "Broken", false, false), ("ModB", "Pack/ModB", true, true)]);
        await Assert.That(picker.Choices[1].Note).IsEqualTo("UniqueModName is missing");
    }

    [Test]
    public async Task Install_ClosesWithTheSelectedMods()
    {
        var picker = Picker();
        var closed = false;
        picker.CloseRequested += (_, _) => closed = true;
        picker.Choices[0].IsSelected = false;

        picker.InstallCommand.Execute(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(picker.Result!.Select(root => root.UniqueModName!)).IsEquivalentTo(["ModB"]);
    }

    [Test]
    public async Task NothingSelected_DisablesInstall()
    {
        var picker = Picker();
        var changes = 0;
        picker.InstallCommand.CanExecuteChanged += (_, _) => changes++;

        picker.Choices[0].IsSelected = false;
        picker.Choices[2].IsSelected = false;

        await Assert.That(picker.InstallCommand.CanExecute(null)).IsFalse();
        await Assert.That(changes).IsEqualTo(2);
    }

    [Test]
    public async Task Cancel_ClosesWithoutAResult()
    {
        var picker = Picker();
        var closed = false;
        picker.CloseRequested += (_, _) => closed = true;

        picker.CancelCommand.Execute(null);

        await Assert.That(closed).IsTrue();
        await Assert.That(picker.Result).IsNull();
    }
}