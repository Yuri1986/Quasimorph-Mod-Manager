using QMM.App.Dialogs.Models;
using QMM.App.Library.Abstractions;
using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;

namespace QMM.Tests.Unit.Library.WhenShowingModDetails;

/// <summary>
/// A scan whose rows can't be built (here the row decorator throws) leaves no stale row in the details panel: its
/// actions would act on a row that is no longer in the library.
/// </summary>
public class ForAFailedRowRebuild : LibraryViewModelTestBase
{
    [Test]
    public async Task TheDetailsPanelDropsTheOldRow()
    {
        var decorator = new FailingDecorator(Builder.BuildRowDecorator());
        Builder.RowDecorator = decorator;
        var library = await RefreshedLibrary(Fixture.ExistingInstall());
        library.SelectedMod = Row(library, "ShowHunger");
        await Assert.That(library.Details.SelectedMod).IsNotNull();

        decorator.Fails = true;
        await library.RefreshCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown.Single().Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(library.Details.SelectedMod).IsNull();
        await Assert.That(library.Details.HasSelectedMod).IsFalse();
    }

    private sealed class FailingDecorator : IModRowDecorator
    {
        private readonly IModRowDecorator _inner;

        public FailingDecorator(IModRowDecorator inner)
        {
            _inner = inner;
        }

        public bool Fails { get; set; }

        public void Decorate(IReadOnlyCollection<ModRowViewModel> rows, ModRowDecoration decoration)
        {
            if (Fails)
            {
                throw new InvalidOperationException("The rows can't be decorated.");
            }

            _inner.Decorate(rows, decoration);
        }
    }
}