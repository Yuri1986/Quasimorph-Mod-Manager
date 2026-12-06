using System.IO.Abstractions;

namespace QMM.Tests.Common.Storage.Services;

/// <summary>
/// The real <see cref="FileSystem" /> that can be told to fail a folder move, to simulate a locked folder at a chosen
/// step of a swap.
/// </summary>
public sealed class FaultInjectingFileSystem : FileSystem
{
    private readonly FaultInjectingDirectory _directory;

    public FaultInjectingFileSystem()
    {
        _directory = new FaultInjectingDirectory(this);
    }

    /// <inheritdoc />
    public override IDirectory Directory => _directory;

    /// <summary>
    /// When set, every <c>Directory.Move</c> for which it returns an exception throws it instead of moving.
    /// </summary>
    public Func<string, string, Exception?>? MoveFault
    {
        get => _directory.MoveFault;
        set => _directory.MoveFault = value;
    }

    private sealed class FaultInjectingDirectory : DirectoryWrapper
    {
        public FaultInjectingDirectory(IFileSystem fileSystem)
            : base(fileSystem)
        {
        }

        public Func<string, string, Exception?>? MoveFault { get; set; }

        public override void Move(string sourceDirName, string destDirName)
        {
            if (MoveFault?.Invoke(sourceDirName, destDirName) is { } fault)
            {
                throw fault;
            }

            base.Move(sourceDirName, destDirName);
        }
    }
}