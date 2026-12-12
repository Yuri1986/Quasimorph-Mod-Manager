using QMM.Tests.Common.Headless.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenOpeningARowsMenu;

/// <summary>
/// Each row's context menu holds the items of both lists and hides those that don't apply. A hidden item is also
/// disabled, so its access key (<c>A</c> for Activate in an active row, <c>D</c> for Deactivate or Move down in an
/// inactive row) can't run its command.
/// </summary>
/// <remarks>
/// The keys themselves can't be pressed here: the headless platform shows a context menu in the window's overlay
/// layer, where Avalonia handles no access keys at all, not even those of the visible items. The test therefore checks
/// the state that keeps the command from running.
/// </remarks>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldDisableTheHiddenItems
{
    private readonly HeadlessSession _session;

    public ShouldDisableTheHiddenItems(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task InAnActiveRow()
    {
        var (enabledItems, activateEnabled) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var menu = RowMenu.Open(library, "MCM");
            var result = (menu.Items(item => item.IsEffectivelyEnabled), menu.Item("Library.Mod.Activate").IsEffectivelyEnabled);
            menu.Menu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(activateEnabled).IsFalse();
        await Assert.That(enabledItems).Contains("Library.Mod.Deactivate");
    }

    [Test]
    public async Task InAnInactiveRow()
    {
        var (enabledItems, hiddenEnabled) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var menu = RowMenu.Open(library, "ShowHunger");
            var result = (menu.Items(item => item.IsEffectivelyEnabled),
                menu.Items(item => !item.IsVisible && item.IsEffectivelyEnabled));
            menu.Menu.Close();
            library.Window.Close();
            return result;
        });

        await Assert.That(hiddenEnabled).IsEmpty();
        await Assert.That(enabledItems).Contains("Library.Mod.Activate");
    }
}