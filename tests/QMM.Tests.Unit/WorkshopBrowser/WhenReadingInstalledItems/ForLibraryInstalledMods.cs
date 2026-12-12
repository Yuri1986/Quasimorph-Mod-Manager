using System.Collections.Specialized;

using NSubstitute;

using QMM.App.Library.Abstractions;
using QMM.App.WorkshopBrowser.Services;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;

namespace QMM.Tests.Unit.WorkshopBrowser.WhenReadingInstalledItems;

/// <summary>
/// The page badges' installed IDs come from the library's installed mods (the model), not from its rows, and follow
/// each change of the library.
/// </summary>
public class ForLibraryInstalledMods
{
    private readonly LibraryFixture _fixture = new();
    private readonly ILibraryState _library = Substitute.For<ILibraryState>();

    [Test]
    public async Task TheIds_AreTheInstalledWorkshopMods()
    {
        _library.InstalledMods.Returns(
        [
            _fixture.Mod("3842888790 Mod", "Mod", new WorkshopModSource(3842888790)),
            _fixture.Mod("Manual", "Manual", new ManualModSource()),
            _fixture.Mod("3732022272 Pinned", "Pinned", new WorkshopModSource(3732022272, Pinned: true)),
        ]);
        using var installed = new LibraryInstalledWorkshopItems(_library);

        await Assert.That(installed.Ids).IsEquivalentTo([3842888790UL, 3732022272UL]);
    }

    [Test]
    public async Task ALibraryChange_IsRaised_UntilDisposed()
    {
        var installed = new LibraryInstalledWorkshopItems(_library);
        var raised = 0;
        installed.Changed += (_, _) => raised++;

        _library.ModsChanged += Raise.Event<NotifyCollectionChangedEventHandler>(
            _library,
            new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
        installed.Dispose();
        _library.ModsChanged += Raise.Event<NotifyCollectionChangedEventHandler>(
            _library,
            new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));

        await Assert.That(raised).IsEqualTo(1);
    }
}