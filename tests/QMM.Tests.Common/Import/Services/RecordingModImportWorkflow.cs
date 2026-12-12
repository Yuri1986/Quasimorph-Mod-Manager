using QMM.App.Import.Abstractions;

namespace QMM.Tests.Common.Import.Services;

/// <summary>
/// An <see cref="IModImportWorkflow" /> that records each request as <c>archive:&lt;path&gt;</c> or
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

    /// <inheritdoc />
    public Task<bool> ImportArchiveAsync(string archivePath, CancellationToken cancellationToken = default)
    {
        _requests.Add($"archive:{archivePath}");
        return Task.FromResult(Result);
    }

    /// <inheritdoc />
    public Task<bool> ImportFolderAsync(string folderPath, CancellationToken cancellationToken = default)
    {
        _requests.Add($"folder:{folderPath}");
        return Task.FromResult(Result);
    }

    /// <inheritdoc />
    public Task<bool> ImportDroppedAsync(string path, CancellationToken cancellationToken = default)
    {
        _requests.Add($"dropped:{path}");
        return Task.FromResult(Result);
    }
}