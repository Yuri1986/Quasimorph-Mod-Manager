using System.Collections.Specialized;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;

namespace QMM.Tests.Unit.Library.WhenReadingLibraryState;

/// <summary>
/// Other parts of the window read the library's rows through <see cref="ILibraryState" />: a read-only list, with an
/// event for every change.
/// </summary>
public class ForTheRows : LibraryViewModelTestBase
{
    [Test]
    public async Task TheRowsCantBeChangedFromOutside()
    {
        var mods = ((ILibraryState)await RefreshedLibrary(Fixture.ExistingInstall())).Mods;

        await Assert.That(mods is ICollection<ModRowViewModel> { IsReadOnly: false }).IsFalse();
        await Assert.That(mods.Count).IsEqualTo(5);
    }

    [Test]
    public async Task AScanRaisesModsChanged_WithTheLibraryAsSender()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var changes = new List<NotifyCollectionChangedAction>();
        object? sender = null;
        ((ILibraryState)library).ModsChanged += (source, e) =>
        {
            sender = source;
            changes.Add(e.Action);
        };

        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(changes).Contains(NotifyCollectionChangedAction.Reset);
        await Assert.That(changes.Count(action => action == NotifyCollectionChangedAction.Add)).IsEqualTo(5);
        await Assert.That(sender).IsSameReferenceAs(library);
    }

    [Test]
    public async Task TheDetailsHostSeesTheSameRows()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());

        await Assert.That(((IModDetailsHost)library).Mods).IsSameReferenceAs(((ILibraryState)library).Mods);
    }
}