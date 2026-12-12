using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Storage.Services;

namespace QMM.Tests.Unit.GameDetection;

/// <summary>
/// An in-memory file system, a fake environment with a home folder and a fake logger. Paths use the host's
/// separators, so the rules of every OS are checked on every OS.
/// </summary>
public abstract class LocatorTestBase
{
    protected static readonly string Home = Path.Combine(Path.GetTempPath(), "qmm-unit", "home");

    protected FakeFileSystem FileSystem { get; } = new();

    protected FakeSystemEnvironment Environment { get; } =
        new FakeSystemEnvironment().WithFolder(System.Environment.SpecialFolder.UserProfile, Home);

    /// <summary>
    /// The <c>&lt;AppData&gt;</c> location the locators take their path comparison from: ordinal (Linux) unless a test
    /// base or test sets another.
    /// </summary>
    protected FixedAppDataLocation Location { get; set; } = new(Home);

    protected FakeLogCollector Logs { get; } = new();

    protected ILogger<T> Logger<T>() => new FakeLogger<T>(Logs);

    protected IEnumerable<FakeLogRecord> Warnings =>
        Logs.GetSnapshot().Where(record => record.Level == LogLevel.Warning);

    protected string AddFolder(params string[] parts)
    {
        var path = Path.Combine(parts);
        FileSystem.Directory.CreateDirectory(path);
        return path;
    }

    protected void AddFile(string path, string content)
    {
        FileSystem.Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        FileSystem.File.WriteAllText(path, content);
    }
}