using Avalonia.Threading;

using QMM.App.Threading.Services;
using QMM.Tests.Common.Headless.Services;

namespace QMM.Tests.UI.Threading.WhenPostingInTheBackground;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldRunAfterTheWorkAlreadyDue
{
    private readonly HeadlessSession _session;

    public ShouldRunAfterTheWorkAlreadyDue(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task EvenWhenThatWorkWasQueuedLater()
    {
        var order = await _session.Dispatch(() =>
        {
            var ran = new List<string>();
            new AvaloniaUiDispatcher().PostBackground(() => ran.Add("background"));
            Dispatcher.UIThread.Post(() => ran.Add("normal"));
            Dispatcher.UIThread.RunJobs();
            return ran;
        });

        await Assert.That(order).IsEquivalentTo(["normal", "background"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
    }
}