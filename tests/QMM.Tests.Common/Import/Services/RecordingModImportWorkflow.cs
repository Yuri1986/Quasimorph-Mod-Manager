using QMM.App.Import.Abstractions;

namespace QMM.Tests.Common.Import.Services;

/// <summary>
/// An <see cref="IModImportWorkflow" /> that records each requested path as <c>archive:&lt;path&gt;</c> or
/// <c>folder:&lt;path&gt;</c> or <c>dropped:&lt;path&gt;</c> and answers <see cref="Result" />.
/// </summary>
public sealed class RecordingModImportWorkflow : IModImportWorkflow
{
    private readonly List<string> _requests = [];

    /// <summary>
    /// The answer to every request: <see langword="true" /> (a mod was installed) by default.
    /// </summary>
    public bool Result { get; set; } = true;

    /// <summary>
    /// The requests, oldest first.
    /// </summary>
    public IReadOnlyList<string> Requests => _requests;

    /// <summary>
    /// How many times the workflow was called (several paths in one call count once).
    /// </summary>
    public int Calls { get; private set; }

    /// <inheritdoc />
    public Task<bool> ImportArchivesAsync(IReadOnlyList<string> archivePaths, CancellationToken cancellationToken = default)
    {
        _requests.AddRange(archivePaths.Select(path => $"archive:{path}"));
        Calls++;
        return Task.FromResult(Result);
    }

    /// <inheritdoc />
    public Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        _requests.Add($"folder:{folderPath}");
        Calls++;
        return Task.FromResult(Result);
    }

    /// <inheritdoc />
    public Task<bool> ImportDroppedAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken = default)
    {
        _requests.AddRange(paths.Select(path => $"dropped:{path}"));
        Calls++;
        return Task.FromResult(Result);
    }
}