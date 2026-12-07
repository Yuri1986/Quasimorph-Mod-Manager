using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Library.Services;
using QMM.Core.Library.Models;
using QMM.Core.LoadOrder.Services;
using QMM.Core.Operations.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.ModPrefs.Services;
using QMM.Tests.Common.Operations.Services;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// A <see cref="StagedOrderEditor" /> over a real staged load order and load-order service, with a fake
/// <c>modprefs.json</c>, a scripted guard and recording dialogs.
/// </summary>
public abstract class StagedOrderEditorTestBase
{
    protected StagedOrderEditorTestBase()
    {
        Staged = new StagedLoadOrder(new LoadOrderStaging());
        Editor = new StagedOrderEditor(
            Staged,
            new LoadOrderStaging(),
            new LoadOrderSorter(),
            new LoadOrderService(ModPrefs, new LoadOrderEditor(), NullLogger<LoadOrderService>.Instance),
            Guard,
            Tracker,
            Dialogs,
            Logger);
    }

    protected StagedLoadOrder Staged { get; }

    protected StagedOrderEditor Editor { get; }

    protected FakeModPrefsStore ModPrefs { get; } = new();

    protected ScriptedOperationGuard Guard { get; } = new();

    protected OperationTracker Tracker { get; } = new();

    protected RecordingDialogService Dialogs { get; } = new();

    protected FakeLogger<StagedOrderEditor> Logger { get; } = new();

    /// <summary>
    /// Takes <paramref name="saved" /> as both <c>modprefs.json</c> and the staged load order, for the mods
    /// <paramref name="installed" /> (UniqueModNames in scan order).
    /// </summary>
    protected void Load(ModLoadOrder saved, params string[] installed)
    {
        ModPrefs.Current = saved;
        Staged.Reset(saved, installed, App.Library.Models.StagedEdits.Discard);
    }

    protected string ActiveNames() => string.Join(",", Staged.ActiveNames);
}