using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMatchTheGoldenScreenshot
{
    private readonly HeadlessSession _session;

    public ShouldMatchTheGoldenScreenshot(HeadlessSession session)
    {
        _session = session;
    }

    [Test]
    public async Task WhenEmpty()
    {
        var goldenFolder = Path.Combine("Shell", "Goldens");
        const string goldenName = "MainWindow.Empty";
        var golden = new GoldenScreenshot(goldenFolder, goldenName);

        var (problem, candidate, others) = await _session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            using Bitmap frame = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("The headless window rendered no frame.");

            var mismatch = golden.Exists ? golden.Compare(frame) : "no golden for this OS yet";
            var saved = mismatch is null ? null : golden.SaveCandidate(frame);

            // Without a golden for this OS, say how the frame compares with the other OSes' goldens.
            var comparisons = golden.Exists
                ? string.Empty
                : string.Join("; ", GoldenScreenshot.OsNames
                    .Select(os => new GoldenScreenshot(goldenFolder, goldenName, os))
                    .Where(other => other.Exists)
                    .Select(other => $"{other.FileName}: {other.Compare(frame) ?? "matches"}"));
            window.Close();
            return (mismatch, saved, comparisons);
        });

        if (!golden.Exists)
        {
            Skip.Test($"No golden {golden.FileName}; review and commit the candidate saved to {candidate}. "
                + $"Compared with the other goldens: {others}");
        }

        await Assert.That(problem).IsNull().Because($"the frame was saved to {candidate}");
    }
}