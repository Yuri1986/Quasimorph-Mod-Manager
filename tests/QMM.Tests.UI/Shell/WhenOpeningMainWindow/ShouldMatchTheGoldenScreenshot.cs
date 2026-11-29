using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Shell.WhenOpeningMainWindow;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMatchTheGoldenScreenshot(HeadlessSession session)
{
    [Test]
    public async Task WhenEmpty()
    {
        var golden = new GoldenScreenshot(Path.Combine("Shell", "Goldens"), "MainWindow.Empty");

        var (problem, candidate) = await session.Dispatch(() =>
        {
            var window = new MainWindow { DataContext = new MainWindowViewModelBuilder().Build() };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            using Bitmap frame = window.CaptureRenderedFrame()
                ?? throw new InvalidOperationException("The headless window rendered no frame.");

            var mismatch = golden.Exists ? golden.Compare(frame) : "no golden for this OS yet";
            var saved = mismatch is null ? null : golden.SaveCandidate(frame);
            window.Close();
            return (mismatch, saved);
        });

        if (!golden.Exists)
        {
            // The PNG is in the message too, because CI logs are easier to reach than its artifacts.
            var png = Convert.ToBase64String(await File.ReadAllBytesAsync(candidate!));
            Skip.Test($"No golden {golden.FileName}; review and commit the candidate saved to {candidate}. PNG (base64): {png}");
        }

        await Assert.That(problem).IsNull().Because($"the frame was saved to {candidate}");
    }
}