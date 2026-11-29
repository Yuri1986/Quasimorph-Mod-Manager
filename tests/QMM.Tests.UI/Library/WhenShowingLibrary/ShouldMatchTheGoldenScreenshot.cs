using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

using QMM.App.Shell.Views;
using QMM.Tests.Common.Headless.Services;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.UI.Support.Services;

namespace QMM.Tests.UI.Library.WhenShowingLibrary;

[ClassDataSource<HeadlessSession>(Shared = SharedType.PerAssembly)]
public class ShouldMatchTheGoldenScreenshot(HeadlessSession session)
{
    [Test]
    public async Task WithTheExistingInstall()
    {
        var goldenFolder = Path.Combine("Library", "Goldens");
        const string goldenName = "MainWindow.Library";
        var golden = new GoldenScreenshot(goldenFolder, goldenName);

        var (problem, candidate) = await session.Dispatch(async () =>
        {
            var builder = new MainWindowViewModelBuilder();
            builder.LibraryLoader.Snapshot = new LibraryFixture().ExistingInstall();
            var viewModel = builder.Build();
            var window = new MainWindow { DataContext = viewModel };
            window.Show();
            await viewModel.Library.RefreshCommand.ExecuteAsync(null);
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
            Skip.Test($"No golden {golden.FileName}; review and commit the candidate saved to {candidate}.");
        }

        await Assert.That(problem).IsNull().Because($"the frame was saved to {candidate}");
    }
}