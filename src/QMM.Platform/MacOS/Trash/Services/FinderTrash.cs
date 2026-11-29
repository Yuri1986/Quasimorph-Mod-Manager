using System.Globalization;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.MacOS.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that asks Finder to delete the item through <c>osascript</c>, so it lands in the Trash
/// with "Put Back" support. The path is passed as an argument, never spliced into the script.
/// </summary>
public sealed class FinderTrash(IProcessRunner processRunner) : ISystemTrash
{
    // macOS may ask the user to allow QMM to control Finder; don't wait for that forever.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

    private static readonly string[] ScriptArguments =
    [
        "-e", "on run argv",
        "-e", "set target to POSIX file (item 1 of argv)",
        "-e", "tell application \"Finder\" to delete target",
        "-e", "end run",
    ];

    /// <inheritdoc />
    public string Name => "Finder";

    /// <inheritdoc />
    public async Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);

        var errors = new List<string>();
        int exitCode;
        try
        {
            exitCode = await processRunner.RunAsync(
                new ProcessRequest("osascript", [.. ScriptArguments, path]),
                line =>
                {
                    if (line.Stream == ProcessOutputStream.StandardError)
                    {
                        errors.Add(line.Text);
                    }
                },
                timeout.Token);
        }
        catch (ProcessStartException exception)
        {
            throw new SystemTrashException($"osascript isn't available: {exception.Message}", exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SystemTrashException("Finder didn't answer in time.", exception);
        }

        if (exitCode != 0)
        {
            throw new SystemTrashException(string.Create(
                CultureInfo.InvariantCulture,
                $"osascript exited with code {exitCode}. {string.Join(" ", errors)}").TrimEnd());
        }
    }
}