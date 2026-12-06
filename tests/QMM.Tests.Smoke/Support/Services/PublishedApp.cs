using System.Runtime.InteropServices;

using QMM.Tests.Smoke.Support.Abstractions;
using QMM.Tests.Smoke.Support.Models;

using TUnit.Core.Interfaces;

namespace QMM.Tests.Smoke.Support.Services;

/// <summary>
/// Locates the published QMM executable: <c>QMM_SMOKE_APP</c> when set (release builds), otherwise a
/// self-contained single-file publish for the current RID into a temporary folder.
/// </summary>
public sealed class PublishedApp : IAsyncInitializer, IDisposable
{
    private static readonly TimeSpan PublishTimeout = TimeSpan.FromMinutes(10);

    private DirectoryInfo? _publishFolder;

    private readonly IProcessRunner _processRunner;

    public PublishedApp(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    /// <summary>
    /// Creates the fixture with the real process runner. TUnit's <c>ClassDataSource</c> needs this constructor.
    /// </summary>
    public PublishedApp()
        : this(new ProcessRunner())
    {
    }

    /// <summary>
    /// Full path of the QMM executable.
    /// </summary>
    public string ExecutablePath { get; private set; } = string.Empty;

    /// <summary>
    /// Runs the published app with <paramref name="arguments" />.
    /// </summary>
    public Task<ProcessResult> RunAsync(IEnumerable<string> arguments, TimeSpan timeout) =>
        _processRunner.RunAsync(ExecutablePath, arguments, timeout);

    /// <inheritdoc />
    public void Dispose()
    {
        if (_publishFolder is not null)
        {
            DeleteWithRetry(_publishFolder);
            _publishFolder = null;
        }
    }

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        var configured = Environment.GetEnvironmentVariable("QMM_SMOKE_APP");
        if (!string.IsNullOrWhiteSpace(configured))
        {
            ExecutablePath = Path.GetFullPath(configured);
            return;
        }

        var repositoryRoot = FindRepositoryRoot();
        _publishFolder = Directory.CreateTempSubdirectory("qmm-smoke-");
        var project = Path.Combine(repositoryRoot, "src", "QMM.App", "QMM.App.csproj");
        var dotnet = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") is { Length: > 0 } host ? host : "dotnet";

        var result = await _processRunner.RunAsync(
            dotnet,
            [
                "publish", project, "-c", "Release", "-r", RuntimeInformation.RuntimeIdentifier,
                "--self-contained", "-p:PublishSingleFile=true", "-o", _publishFolder.FullName,
            ],
            PublishTimeout,
            repositoryRoot);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"dotnet publish failed:{Environment.NewLine}{result.StandardOutput}{result.StandardError}");
        }

        ExecutablePath = Path.Combine(_publishFolder.FullName, OperatingSystem.IsWindows() ? "QMM.exe" : "QMM");
    }

    // Windows can keep a just-exited executable open for a moment (image unmapping, antivirus scans), so the first
    // delete may fail with an IOException even though QMM has exited.
    private static void DeleteWithRetry(DirectoryInfo folder)
    {
        const int attempts = 20;
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                folder.Delete(recursive: true);
                return;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException && attempt < attempts)
            {
                Thread.Sleep(TimeSpan.FromMilliseconds(500));
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "QMM.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("QMM.slnx not found above the test folder; set QMM_SMOKE_APP instead.");
    }
}