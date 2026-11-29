using System.Globalization;

using QMM.Core.Processes.Abstractions;
using QMM.Core.Processes.Exceptions;
using QMM.Core.Processes.Models;
using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.Linux.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> through <c>gio trash</c> (GLib), which handles trash folders on other file systems too.
/// </summary>
public sealed class GioTrash(IProcessRunner processRunner) : ISystemTrash
{
    /// <inheritdoc />
    public string Name => "gio trash";

    /// <inheritdoc />
    public async Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var errors = new List<string>();
        int exitCode;
        try
        {
            exitCode = await processRunner.RunAsync(
                new ProcessRequest("gio", ["trash", "--", path]),
                line => errors.Add(line.Text),
                cancellationToken);
        }
        catch (ProcessStartException exception)
        {
            throw new SystemTrashException($"gio isn't available: {exception.Message}", exception);
        }

        if (exitCode != 0)
        {
            throw new SystemTrashException(string.Create(
                CultureInfo.InvariantCulture,
                $"gio exited with code {exitCode}. {string.Join(" ", errors)}").TrimEnd());
        }
    }
}