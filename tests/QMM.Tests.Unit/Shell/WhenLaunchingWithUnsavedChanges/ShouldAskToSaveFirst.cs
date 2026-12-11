using QMM.App.Dialogs.Models;
using QMM.App.Dialogs.ViewModels;
using QMM.App.Shell.ViewModels;
using QMM.Tests.Unit.Library;

namespace QMM.Tests.Unit.Shell.WhenLaunchingWithUnsavedChanges;

/// <summary>
/// Spec "Status bar": Launch game with changes not applied yet asks Apply and launch / Launch without applying / Cancel.
/// </summary>
public class ShouldAskToSaveFirst : LibraryViewModelTestBase
{
    private async Task<MainWindowViewModel> WithOneChange()
    {
        Builder.UseLibrary(Fixture.ExistingInstall());
        var viewModel = Builder.Build();
        await viewModel.Library.RefreshCommand.ExecuteAsync(null);
        await Row(viewModel.Library, "ShowHunger").ToggleActiveCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Test]
    public async Task SaveAndLaunch_SavesThenLaunches()
    {
        var viewModel = await WithOneChange();
        Builder.Dialogs.Answer(StatusBarViewModel.SaveAndLaunch);

        await viewModel.StatusBar.LaunchGameCommand.ExecuteAsync(null);

        var dialog = (MessageDialogViewModel)Builder.Dialogs.Shown.Single().ViewModel!;
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Question);
        await Assert.That(dialog.Message).Contains("1 change");
        await Assert.That(Builder.ModPrefs.Current!.Disabled).IsEmpty();
        await Assert.That(Builder.Game.Calls).IsEquivalentTo(["LaunchGameAsync"]);
    }

    [Test]
    public async Task LaunchWithoutSaving_KeepsTheChangesStaged()
    {
        var viewModel = await WithOneChange();
        Builder.Dialogs.Answer(StatusBarViewModel.LaunchWithoutSaving);

        await viewModel.StatusBar.LaunchGameCommand.ExecuteAsync(null);

        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(viewModel.Library.HasChanges).IsTrue();
        await Assert.That(Builder.Game.Calls).IsEquivalentTo(["LaunchGameAsync"]);
    }

    [Test]
    public async Task Cancel_LaunchesNothing()
    {
        var viewModel = await WithOneChange();

        await viewModel.StatusBar.LaunchGameCommand.ExecuteAsync(null);

        await Assert.That(Builder.Game.Calls).IsEmpty();
        await Assert.That(Builder.ModPrefs.WriteCount).IsEqualTo(0);
    }

    [Test]
    public async Task AFailedSave_LaunchesNothing()
    {
        var viewModel = await WithOneChange();
        Builder.Dialogs.Answer(StatusBarViewModel.SaveAndLaunch);
        Builder.Guard.Decision = App.Operations.Models.GuardDecision.Refused;

        await viewModel.StatusBar.LaunchGameCommand.ExecuteAsync(null);

        await Assert.That(Builder.Game.Calls).IsEmpty();
    }

    [Test]
    public async Task WithoutChanges_ItLaunchesWithoutAsking()
    {
        Builder.UseLibrary(Fixture.ExistingInstall());
        var viewModel = Builder.Build();
        await viewModel.Library.RefreshCommand.ExecuteAsync(null);

        await viewModel.StatusBar.LaunchGameCommand.ExecuteAsync(null);

        await Assert.That(Builder.Dialogs.Shown).IsEmpty();
        await Assert.That(Builder.Game.Calls).IsEquivalentTo(["LaunchGameAsync"]);
    }
}