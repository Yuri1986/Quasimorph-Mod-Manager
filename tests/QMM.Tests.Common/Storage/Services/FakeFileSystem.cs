using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;

namespace QMM.Tests.Common.Storage.Services;

/// <summary>
/// In-memory <see cref="IFileSystem" /> (TestableIO's <see cref="MockFileSystem" />) that can be told to fail a
/// file move, to simulate a crash or a locked file at the moment a save replaces its target.
/// </summary>
public sealed class FakeFileSystem : MockFileSystem
{
    private readonly FaultInjectingFile _file;

    public FakeFileSystem()
    {
        _file = new FaultInjectingFile(this);
    }

    /// <inheritdoc />
    public override IFile File => _file;

    /// <summary>
    /// When set, every <c>File.Move</c> whose destination matches throws the returned exception instead of moving.
    /// </summary>
    public Func<string, string, Exception?>? MoveFault
    {
        get => _file.MoveFault;
        set => _file.MoveFault = value;
    }

    private sealed class FaultInjectingFile : MockFile
    {
        public FaultInjectingFile(MockFileSystem fileSystem)
            : base(fileSystem)
        {
        }

        public Func<string, string, Exception?>? MoveFault { get; set; }

        public override void Move(string sourceFileName, string destFileName) =>
            Move(sourceFileName, destFileName, overwrite: false);

        public override void Move(string sourceFileName, string destFileName, bool overwrite)
        {
            if (MoveFault?.Invoke(sourceFileName, destFileName) is { } fault)
            {
                throw fault;
            }

            base.Move(sourceFileName, destFileName, overwrite);
        }
    }
}