using System.Diagnostics;
using System.Globalization;

namespace QMM.Tests.Integration.Processes;

/// <summary>
/// A temp folder for process tests, and cleanup of a background process whose id a test's shell command wrote to
/// <see cref="PidFile" /> (<c>echo $! &gt; ...</c>), so no test leaves a process behind.
/// </summary>
public abstract class ProcessTestBase
{
    protected ProcessTestBase()
    {
        Folder = Directory.CreateTempSubdirectory("qmm-it-process-").FullName;
        PidFile = Path.Combine(Folder, "background.pid");
    }

    protected string Folder { get; }

    protected string PidFile { get; }

    [After(Test)]
    public void KillBackgroundProcessAndDeleteFolder()
    {
        if (File.Exists(PidFile)
            && int.TryParse(File.ReadAllText(PidFile).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
        {
            try
            {
                using var process = Process.GetProcessById(id);
                process.Kill();
            }
            catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
            {
                // Already gone.
            }
        }

        Directory.Delete(Folder, recursive: true);
    }

    /// <summary>
    /// Waits up to <paramref name="timeout" /> for <paramref name="path" /> to exist with content.
    /// </summary>
    protected static async Task<bool> WaitForFileAsync(string path, TimeSpan timeout)
    {
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.Elapsed < timeout)
        {
            if (File.Exists(path) && new FileInfo(path).Length > 0)
            {
                return true;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100));
        }

        return false;
    }
}