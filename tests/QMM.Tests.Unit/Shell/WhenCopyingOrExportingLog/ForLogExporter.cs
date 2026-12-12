using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.App.Shell.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Shell.WhenCopyingOrExportingLog;

public class ForLogExporter
{
    private readonly MainWindowViewModelBuilder _builder = new();

    [Test]
    public async Task ExportWritesTheTextWithALineBreak()
    {
        var folder = Path.Combine(Path.GetTempPath(), "qmm-log-exporter");
        var path = Path.Combine(folder, "out.txt");
        _builder.FileSystem.Directory.CreateDirectory(folder);
        _builder.FilePicker.Answer(path);

        await _builder.BuildLogExporter().ExportAsync(() => "line");

        await Assert.That(_builder.FileSystem.File.ReadAllText(path)).IsEqualTo("line" + Environment.NewLine);
    }

    [Test]
    public async Task ExportTakesTheTextAfterTheFileWasPicked()
    {
        var folder = Path.Combine(Path.GetTempPath(), "qmm-log-exporter");
        var path = Path.Combine(folder, "out.txt");
        _builder.FileSystem.Directory.CreateDirectory(folder);
        _builder.FilePicker.Answer(path);
        var log = "first";
        _builder.FilePicker.WhileSaving = () => log += Environment.NewLine + "added while picking";

        await _builder.BuildLogExporter().ExportAsync(() => log);

        await Assert.That(_builder.FileSystem.File.ReadAllText(path))
            .IsEqualTo("first" + Environment.NewLine + "added while picking" + Environment.NewLine);
    }

    [Test]
    public async Task AFailedWriteSaysWhy()
    {
        _builder.FilePicker.Answer(Path.Combine(Path.GetTempPath(), "qmm-log-exporter-missing", "out.txt"));

        await _builder.BuildLogExporter().ExportAsync(() => "line");

        await Assert.That(_builder.Dialogs.Shown.Single().Title).IsEqualTo("Can't export the log");
    }

    [Test]
    public async Task AFailedWriteIsLoggedAsAnErrorBeforeTheDialog()
    {
        var logger = new FakeLogger<LogExporter>();
        var loggedBeforeDialog = 0;
        _builder.Dialogs.Showing = _ => loggedBeforeDialog = logger.Collector.Count;
        _builder.FilePicker.Answer(Path.Combine(Path.GetTempPath(), "qmm-log-exporter-missing", "out.txt"));

        await _builder.BuildLogExporter(logger).ExportAsync(() => "line");

        var entry = logger.Collector.GetSnapshot().Single();
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Error);
        await Assert.That(entry.Exception).IsNotNull();
        await Assert.That(loggedBeforeDialog).IsEqualTo(1);
    }
}