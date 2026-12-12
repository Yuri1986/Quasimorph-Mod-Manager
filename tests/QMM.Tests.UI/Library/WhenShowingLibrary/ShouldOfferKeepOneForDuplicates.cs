using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;

using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenShowingLibrary;

/// <summary>
/// Spec acceptance test 6: both copies of the duplicate <c>Crynano_ModConfigMenu</c> carry a warning, and the details
/// panel offers "Keep this copy".
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldOfferKeepOneForDuplicates
{
    private readonly HeadlessSession _session;

    public ShouldOfferKeepOneForDuplicates(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task AndRemoveTheOtherFolderWhenOneIsKept()
    {
        var (footer, warning, keepVisible, removed) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var footerText = library.Find<TextBlock>("Library.Warnings.Text").Text;
            var centre = library.CentreOf(library.Find<ListBoxItem>("Library.Mod.3469678797 Mod Configuration Menu"));
            library.Window.MouseDown(centre, MouseButton.Left);
            library.Window.MouseUp(centre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var warningText = library.Find<TextBlock>("Details.Warning.Text").Text;
            var keep = library.Find<Button>("Details.KeepThisCopy");
            var visible = keep.IsEffectivelyVisible;
            var keepCentre = library.CentreOf(keep);
            library.Window.MouseDown(keepCentre, MouseButton.Left);
            library.Window.MouseUp(keepCentre, MouseButton.Left);
            LibraryWindow.Settle(library.Window);
            var result = (footerText, warningText, visible, string.Join(",", library.Builder.Removal.BatchRequests.SelectMany(mods => mods).Select(mod => mod.Folder)));
            library.Window.Close();
            return result;
        });

        await Assert.That(footer).IsEqualTo("2 warnings");
        await Assert.That(warning!).Contains("Crynano_ModConfigMenu");
        await Assert.That(keepVisible).IsTrue();
        await Assert.That(removed).IsEqualTo("MCM");
    }
}