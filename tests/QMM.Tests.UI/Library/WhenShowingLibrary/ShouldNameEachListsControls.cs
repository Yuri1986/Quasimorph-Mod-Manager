using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Library.WhenShowingLibrary;

/// <summary>
/// Both lists share one view; the UI and E2E tests find their controls by the AutomationIds each list had when it had
/// its own XAML, and only the Active list takes drops and explains that filtering turns them off.
/// </summary>
[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldNameEachListsControls
{
    private static readonly string[] Parts =
    [
        "Search", "ClearSearch", "Count", "List", "Empty", "Selection", "Selection.Text", "Selection.Sync",
        "Selection.Remove",
    ];

    private readonly HeadlessSession _session;

    public ShouldNameEachListsControls(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    [Arguments("Inactive", "Activate")]
    [Arguments("Active", "Deactivate")]
    public async Task WithTheListsNameInEveryId(string listName, string primary)
    {
        var ids = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var result = library.Window.GetVisualDescendants().OfType<Control>()
                .Select(AutomationProperties.GetAutomationId)
                .OfType<string>()
                .Where(id => id.StartsWith($"Library.{listName}.", StringComparison.Ordinal))
                .ToList();
            library.Window.Close();
            return result;
        });

        // Only the Inactive list has a sort menu (issue #177).
        string[] sort = listName == "Inactive" ? ["Library.Inactive.Sort", "Library.Inactive.Sort.Text"] : [];
        string[] expected = [.. Parts.Select(part => $"Library.{listName}.{part}"), $"Library.{listName}.Selection.{primary}", $"Library.{listName}.Summary", .. sort];
        await Assert.That(ids).IsEquivalentTo(expected);
    }

    [Test]
    public async Task AndOnlyTheActiveListTakesDrops_UntilItIsFiltered_WhichItsHintExplains()
    {
        var (inactiveDrops, activeDrops, hintBefore, filteredDrops, hintAfter) = await _session.Dispatch(async () =>
        {
            var library = await LibraryWindow.ShowAsync();
            var inactive = DragDrop.GetAllowDrop(library.Find<ListBox>("Library.Inactive.List"));
            var active = library.Find<ListBox>("Library.Active.List");
            var drops = DragDrop.GetAllowDrop(active);
            library.ViewModel.Library.Inactive.SearchText = "MCM";
            LibraryWindow.Settle(library.Window);
            var before = HintShown(library);
            library.ViewModel.Library.Active.SearchText = "MCM";
            LibraryWindow.Settle(library.Window);
            var result = (inactive, drops, before, DragDrop.GetAllowDrop(active), HintShown(library));
            library.Window.Close();
            return result;
        });

        await Assert.That(inactiveDrops).IsFalse();
        await Assert.That(activeDrops).IsTrue();
        await Assert.That(hintBefore).IsFalse();
        await Assert.That(filteredDrops).IsFalse();
        await Assert.That(hintAfter).IsTrue();
    }

    private static bool HintShown(LibraryWindow library) => library.Window.GetVisualDescendants().OfType<TextBlock>()
        .Any(text => text.IsEffectivelyVisible && text.Text?.StartsWith("Positions stay", StringComparison.Ordinal) == true);
}