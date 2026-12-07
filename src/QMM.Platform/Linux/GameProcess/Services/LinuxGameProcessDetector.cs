using System.Globalization;
using System.IO.Abstractions;
using System.Text;

using QMM.Core.GameProcess.Abstractions;
using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Models;

namespace QMM.Platform.Linux.GameProcess.Services;

/// <summary>
/// <see cref="IGameProcessDetector" /> for Linux: a native process named after one of the game names, or any process
/// whose <c>/proc/&lt;pid&gt;/cmdline</c> contains the Windows executable (Wine, Proton, Heroic).
/// </summary>
public sealed class LinuxGameProcessDetector : IGameProcessDetector
{
    private const string ProcFolder = "/proc";

    private readonly IRunningProcessList _processes;
    private readonly IGameProcessMatcher _matcher;
    private readonly IFileSystem _fileSystem;

    public LinuxGameProcessDetector(
        IRunningProcessList processes,
        IGameProcessMatcher matcher,
        IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(processes);
        ArgumentNullException.ThrowIfNull(matcher);
        ArgumentNullException.ThrowIfNull(fileSystem);
        _processes = processes;
        _matcher = matcher;
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public Task<RunningProcessInfo?> FindRunningGameAsync(
        IReadOnlyCollection<string> gameNames,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameNames);
        cancellationToken.ThrowIfCancellationRequested();

        // Listing the processes and reading every command line block, so keep them off the caller's (UI) thread.
        return Task.Run(() => FindRunningGame(gameNames, cancellationToken), cancellationToken);
    }

    private RunningProcessInfo? FindRunningGame(IReadOnlyCollection<string> gameNames, CancellationToken cancellationToken)
    {
        var running = _processes.GetProcesses();
        var byName = running.FirstOrDefault(process => _matcher.MatchesProcessName(process.Name, gameNames));
        if (byName is not null)
        {
            return byName;
        }

        foreach (var (id, commandLine) in ReadCommandLines())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (_matcher.MatchesCommandLine(commandLine, gameNames))
            {
                var name = running.FirstOrDefault(process => process.Id == id)?.Name ?? commandLine;
                return new RunningProcessInfo(id, name);
            }
        }

        return null;
    }

    private IEnumerable<(int Id, string CommandLine)> ReadCommandLines()
    {
        IEnumerable<string> folders;
        try
        {
            folders = [.. _fileSystem.Directory.EnumerateDirectories(ProcFolder)];
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            yield break;
        }

        foreach (var folder in folders)
        {
            if (!int.TryParse(_fileSystem.Path.GetFileName(folder), NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                continue;
            }

            var commandLine = ReadCommandLine(_fileSystem.Path.Combine(folder, "cmdline"));
            if (commandLine is not null)
            {
                yield return (id, commandLine);
            }
        }
    }

    private string? ReadCommandLine(string file)
    {
        try
        {
            // The arguments are separated, and usually ended, by null characters.
            var text = Encoding.UTF8.GetString(_fileSystem.File.ReadAllBytes(file));
            return text.Replace('\0', ' ').TrimEnd();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The process exited, or belongs to another user.
            return null;
        }
    }
}