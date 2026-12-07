using System.Collections.Specialized;

using QMM.App.Library.Abstractions;

namespace QMM.Tests.Unit.Library.WhenDisposingLibrary;

/// <summary>
/// The container disposes the one library once for each registration that forwards to it; only the first call clears
/// the rows (one Reset for the subscribers).
/// </summary>
public class ShouldReleaseOnce : LibraryViewModelTestBase
{
    [Test]
    public async Task ASecondDisposeChangesNothing()
    {
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        var resets = 0;
        ((ILibraryState)library).ModsChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Reset)
            {
                resets++;
            }
        };

        library.Dispose();
        library.Dispose();
        library.Dispose();

        await Assert.That(resets).IsEqualTo(1);
        await Assert.That(library.Mods).IsEmpty();
    }
}