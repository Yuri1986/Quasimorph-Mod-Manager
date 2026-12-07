using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;

namespace QMM.Tests.Common.Storage.Services;

/// <summary>
/// In-memory <see cref="IFileSystem" /> (TestableIO's <see cref="MockFileSystem" />) that can be told to fail a
/// file or folder move or a file delete, to simulate a crash, a locked file or another volume, and to run code before
/// each file copy.
/// </summary>
public sealed class FakeFileSystem : MockFileSystem
{
    private readonly FaultInjectingFile _file;
    // Null while MockFileSystem's constructor runs, which already uses Directory.
    private readonly FaultInjectingDirectory? _directory;

    public FakeFileSystem()
    {
        _file = new FaultInjectingFile(this);
        _directory = new FaultInjectingDirectory(this, base.Directory.GetCurrentDirectory());
    }

    /// <inheritdoc />
    public override IFile File => _file;

    /// <inheritdoc />
    public override IDirectory Directory => _directory ?? base.Directory;

    /// <summary>
    /// When set, every <c>Directory.Move</c> for which it returns an exception throws it instead of moving.
    /// </summary>
    public Func<string, string, Exception?>? DirectoryMoveFault
    {
        get => _directory!.MoveFault;
        set => _directory!.MoveFault = value;
    }

    /// <summary>
    /// When set, runs with the source and destination before every <c>File.Copy</c>.
    /// </summary>
    public Action<string, string>? BeforeCopy
    {
        get => _file.BeforeCopy;
        set => _file.BeforeCopy = value;
    }

    /// <summary>
    /// When set, every <c>File.Move</c> whose destination matches throws the returned exception instead of moving.
    /// </summary>
    public Func<string, string, Exception?>? MoveFault
    {
        get => _file.MoveFault;
        set => _file.MoveFault = value;
    }

    /// <summary>
    /// When set, every <c>File.Delete</c> for which it returns an exception throws it instead of deleting.
    /// </summary>
    public Func<string, Exception?>? DeleteFault
    {
        get => _file.DeleteFault;
        set => _file.DeleteFault = value;
    }

    /// <summary>
    /// When set, every <c>Directory.Delete</c> for which it returns an exception throws it instead of deleting.
    /// </summary>
    public Func<string, Exception?>? DirectoryDeleteFault
    {
        get => _directory!.DeleteFault;
        set => _directory!.DeleteFault = value;
    }

    private sealed class FaultInjectingFile : MockFile
    {
        public FaultInjectingFile(MockFileSystem fileSystem)
            : base(fileSystem)
        {
        }

        public Func<string, string, Exception?>? MoveFault { get; set; }

        public Action<string, string>? BeforeCopy { get; set; }

        public Func<string, Exception?>? DeleteFault { get; set; }

        public override void Delete(string path)
        {
            if (DeleteFault?.Invoke(path) is { } fault)
            {
                throw fault;
            }

            base.Delete(path);
        }

        public override void Copy(string sourceFileName, string destFileName) =>
            Copy(sourceFileName, destFileName, overwrite: false);

        public override void Copy(string sourceFileName, string destFileName, bool overwrite)
        {
            BeforeCopy?.Invoke(sourceFileName, destFileName);
            base.Copy(sourceFileName, destFileName, overwrite);
        }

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

    private sealed class FaultInjectingDirectory : MockDirectory
    {
        public FaultInjectingDirectory(MockFileSystem fileSystem, string currentDirectory)
            : base(fileSystem, currentDirectory)
        {
        }

        public Func<string, string, Exception?>? MoveFault { get; set; }

        public Func<string, Exception?>? DeleteFault { get; set; }

        public override void Delete(string path) => Delete(path, recursive: false);

        public override void Delete(string path, bool recursive)
        {
            if (DeleteFault?.Invoke(path) is { } fault)
            {
                throw fault;
            }

            base.Delete(path, recursive);
        }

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