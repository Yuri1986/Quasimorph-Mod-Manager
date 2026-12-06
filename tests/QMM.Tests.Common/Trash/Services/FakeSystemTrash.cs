using System.IO.Abstractions;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Tests.Common.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> that either deletes the item from a fake file system (as if it went to the trash) or
/// fails with a <see cref="SystemTrashException" />. Records every path it was given.
/// </summary>
public sealed class FakeSystemTrash : ISystemTrash
{
    private readonly IFileSystem _fileSystem;
    private readonly string? _failure;

    public FakeSystemTrash(string name, IFileSystem fileSystem, string? failure = null)
    {
        Name = name;
        _fileSystem = fileSystem;
        _failure = failure;
    }

    /// <summary>
    /// Every path passed in, in order.
    /// </summary>
    public List<string> Calls { get; } = [];

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        Calls.Add(path);
        if (_failure is not null)
        {
            throw new SystemTrashException(_failure);
        }

        if (_fileSystem.Directory.Exists(path))
        {
            _fileSystem.Directory.Delete(path, recursive: true);
        }
        else
        {
            _fileSystem.File.Delete(path);
        }

        return Task.CompletedTask;
    }
}