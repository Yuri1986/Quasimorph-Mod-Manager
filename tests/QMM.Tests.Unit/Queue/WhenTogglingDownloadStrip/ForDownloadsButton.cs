using QMM.Core.ModUpdates.Models;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Queue.WhenTogglingDownloadStrip;

public class ForDownloadsButton
{
    private readonly MainWindowViewModelBuilder _builder = new();

    private void StartUpdate() =>
        _builder.UpdateStrip.Report(new ModUpdateItemProgress("workshop:1", "Mod", ModUpdateItemKind.Workshop, ModUpdateItemStage.Downloading));

    [Test]
    public async Task ItShowsOnlyWhileDownloading()
    {
        var queue = _builder.Build().Queue;
        await queue.LoadAsync();
        var before = queue.IsDownloading;

        StartUpdate();
        var during = queue.IsDownloading;
        _builder.UpdateStrip.Clear();

        await Assert.That(before).IsFalse();
        await Assert.That(during).IsTrue();
        await Assert.That(queue.IsDownloading).IsFalse();
    }

    [Test]
    public async Task ClickingIt_HidesAndShowsTheStrip()
    {
        var queue = _builder.Build().Queue;
        await queue.LoadAsync();
        StartUpdate();

        queue.ToggleStripCommand.Execute(null);
        var hidden = queue.IsStripVisible;
        queue.ToggleStripCommand.Execute(null);

        await Assert.That(hidden).IsFalse();
        await Assert.That(queue.IsStripVisible).IsTrue();
    }

    [Test]
    public async Task AHiddenStrip_ShowsAgainOnceTheDownloadsEnd()
    {
        var queue = _builder.Build().Queue;
        await queue.LoadAsync();
        StartUpdate();
        queue.ToggleStripCommand.Execute(null);

        _builder.UpdateStrip.Clear();

        await Assert.That(queue.IsStripHidden).IsFalse();
    }

    [Test]
    public async Task ADisposedPanel_NoLongerFollowsTheStrip()
    {
        var queue = _builder.Build().Queue;
        await queue.LoadAsync();
        var changes = new List<string?>();
        queue.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

        queue.Dispose();
        StartUpdate();

        await Assert.That(changes).IsEmpty();
    }
}