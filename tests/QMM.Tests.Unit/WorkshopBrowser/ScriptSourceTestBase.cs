using System.IO.Abstractions.TestingHelpers;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using NSubstitute;

using QMM.Core.AppData.Abstractions;
using QMM.Core.WorkshopBrowser.Models;
using QMM.Core.WorkshopBrowser.Services;

namespace QMM.Tests.Unit.WorkshopBrowser;

/// <summary>
/// A <see cref="FileWorkshopScriptSource" /> on a mock file system, with the bundled script under a fake executable
/// folder and the copy under a fake <c>&lt;AppData&gt;</c>.
/// </summary>
public abstract class ScriptSourceTestBase
{
    protected ScriptSourceTestBase()
    {
        var root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-script");
        BundledPath = FileSystem.Path.Combine(root, "app", "Assets", "workshop.js");
        CopyPath = FileSystem.Path.Combine(root, "appdata", "workshop.js");
        var paths = Substitute.For<IAppDataPaths>();
        paths.WorkshopScriptFile.Returns(CopyPath);
        Source = new FileWorkshopScriptSource(
            FileSystem,
            new WorkshopScriptLocation(BundledPath),
            paths,
            new WorkshopScriptVersionReader(),
            Logger);
    }

    protected MockFileSystem FileSystem { get; } = new();

    protected FakeLogger<FileWorkshopScriptSource> Logger { get; } = new();

    protected string BundledPath { get; }

    protected string CopyPath { get; }

    protected FileWorkshopScriptSource Source { get; }

    protected IReadOnlyList<FakeLogRecord> Records(LogLevel level) =>
        [.. Logger.Collector.GetSnapshot().Where(record => record.Level == level)];
}