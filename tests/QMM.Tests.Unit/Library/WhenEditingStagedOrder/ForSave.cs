using QMM.App.Dialogs.Models;
using QMM.App.Operations.Models;
using QMM.Core.Library.Models;
using QMM.Core.ModPrefs.Exceptions;
using QMM.Core.Operations.Models;

namespace QMM.Tests.Unit.Library.WhenEditingStagedOrder;

/// <summary>
/// Save writes the staged load order through the guard (the Enable/disable operation) and reports what went wrong.
/// </summary>
public class ForSave : StagedOrderEditorTestBase
{
    public ForSave()
    {
        Load(new ModLoadOrder(["A", "B", "C"], []), "A", "B", "C");
    }

    [Test]
    public async Task WithoutChanges_NothingIsWritten_AndNothingIsLeftUnsaved()
    {
        var savedCalls = 0;

        await Assert.That(await Editor.SaveAsync(() => savedCalls++)).IsTrue();

        await Assert.That(Guard.Requests).IsEmpty();
        await Assert.That(ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(savedCalls).IsEqualTo(0);
    }

    [Test]
    public async Task WithOnlyListChanges_NothingIsWritten_ButSavedRuns()
    {
        var savedCalls = 0;
        Staged.SetListChanges(1);

        await Assert.That(await Editor.SaveAsync(() => savedCalls++)).IsTrue();

        await Assert.That(Guard.Requests).IsEmpty();
        await Assert.That(ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(savedCalls).IsEqualTo(1);
    }

    [Test]
    public async Task WritesTheStagedOrder_ThenRunsSaved_WhileTheSaveIsTracked()
    {
        Editor.Deactivate(["A"]);
        IReadOnlyList<string>? runningWhenSaved = null;

        var result = await Editor.SaveAsync(() => runningWhenSaved = Tracker.Running);

        await Assert.That(result).IsTrue();
        await Assert.That(Guard.Requests).IsEquivalentTo([Operation.EnableDisable]);
        await Assert.That(ModPrefs.Current!.Disabled).IsEquivalentTo(["A"]);
        await Assert.That(Staged.HasChanges).IsFalse();
        await Assert.That(runningWhenSaved).IsEquivalentTo(["Saving the load order"]);
        await Assert.That(Tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task ARefusedGuard_KeepsTheChanges()
    {
        Editor.Deactivate(["A"]);
        Guard.Decision = GuardDecision.Refused;
        var savedCalls = 0;

        await Assert.That(await Editor.SaveAsync(() => savedCalls++)).IsFalse();

        await Assert.That(ModPrefs.WriteCount).IsEqualTo(0);
        await Assert.That(Staged.HasChanges).IsTrue();
        await Assert.That(savedCalls).IsEqualTo(0);
    }

    [Test]
    public async Task WithoutAGameDataFolder_SaysWhy()
    {
        Editor.Deactivate(["A"]);
        ModPrefs.Current = null;
        var savedCalls = 0;

        await Assert.That(await Editor.SaveAsync(() => savedCalls++)).IsFalse();

        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Title).IsEqualTo("Can't save the load order");
        await Assert.That(dialog.Message).IsEqualTo("The game data folder isn't set, so modprefs.json can't be written.");
        await Assert.That(Staged.HasChanges).IsTrue();
        await Assert.That(savedCalls).IsEqualTo(0);
    }

    [Test]
    public async Task AnUnreadableFile_IsReportedAndLogged()
    {
        Editor.Deactivate(["A"]);
        ModPrefs.Failure = new ModPrefsUnreadableException("modprefs.json", "it isn't valid JSON");

        await Assert.That(await Editor.SaveAsync(() => { })).IsFalse();

        var dialog = Dialogs.Shown.Single();
        await Assert.That(dialog.Kind).IsEqualTo(DialogKind.Error);
        await Assert.That(dialog.Message).Contains("it isn't valid JSON");
        await Assert.That(Logger.LatestRecord.Exception).IsTypeOf<ModPrefsUnreadableException>();
        await Assert.That(Staged.HasChanges).IsTrue();
        await Assert.That(ActiveNames()).IsEqualTo("B,C");
        await Assert.That(Tracker.IsBusy).IsFalse();
    }

    [Test]
    public async Task AnError_IsShownAfterTheSaveStoppedBeingTracked()
    {
        Editor.Deactivate(["A"]);
        ModPrefs.Current = null;
        var busyAtDialog = true;
        Dialogs.Showing = _ => busyAtDialog = Tracker.IsBusy;

        _ = await Editor.SaveAsync(() => { });

        await Assert.That(Dialogs.Shown).Count().IsEqualTo(1);
        await Assert.That(busyAtDialog).IsFalse();
    }

    [Test]
    public async Task EditsStagedWhileTheFileIsWritten_StayStaged()
    {
        Editor.Deactivate(["A"]);
        Tracker.Changed += (_, _) =>
        {
            if (Tracker.IsBusy)
            {
                Editor.Deactivate(["B"]);
            }
        };

        await Assert.That(await Editor.SaveAsync(() => { })).IsTrue();

        await Assert.That(ModPrefs.Current!.Disabled).IsEquivalentTo(["A"]);
        await Assert.That(ActiveNames()).IsEqualTo("C");
        await Assert.That(Staged.ChangeCount).IsEqualTo(1);
    }

    [Test]
    public async Task AnEditThatReusesTheStagedInstanceWhileTheFileIsWritten_StaysStaged()
    {
        Editor.Deactivate(["A"]);
        var order = new List<string>(Staged.Staged!.Order);
        Staged.Edit(staged => new ModLoadOrder(order, staged.Disabled));
        Tracker.Changed += (_, _) =>
        {
            if (Tracker.IsBusy)
            {
                // Moves C above B in the list the staged instance holds, and hands back that same instance.
                Staged.Edit(staged =>
                {
                    (order[order.IndexOf("B")], order[order.IndexOf("C")]) = ("C", "B");
                    return staged;
                });
            }
        };

        await Assert.That(await Editor.SaveAsync(() => { })).IsTrue();

        await Assert.That(string.Join(",", ModPrefs.Current!.Order)).IsEqualTo("B,C,A");
        await Assert.That(ActiveNames()).IsEqualTo("C,B");
        await Assert.That(Staged.ChangeCount).IsEqualTo(1);
    }
}