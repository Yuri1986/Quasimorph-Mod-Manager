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

    /// <summary>
    /// When set, every <c>File.Create</c> for which it returns an exception throws it instead of creating the file.
    /// </summary>
    public Func<string, Exception?>? CreateFault
    {
        get => _file.CreateFault;
        set => _file.CreateFault = value;
    }

    /// <summary>
    /// When set, runs with the path before every <c>Directory.Exists</c> (to block it, for example).
    /// </summary>
    public Action<string?>? BeforeDirectoryExists
    {
        get => _directory!.BeforeExists;
        set => _directory!.BeforeExists = value;
    }

    /// <summary>
    /// When set, runs with the path before every <c>Directory.CreateDirectory</c> (to block it or make it throw, for
    /// example).
    /// </summary>
    public Action<string>? BeforeCreateDirectory
    {
        get => _directory!.BeforeCreate;
        set => _directory!.BeforeCreate = value;
    }

    /// <summary>
    /// When set, every recursive or filtered <c>Directory.EnumerateFiles</c> for which it returns an exception throws it
    /// instead of listing.
    /// </summary>
    public Func<string, Exception?>? EnumerateFilesFault
    {
        get => _directory!.EnumerateFilesFault;
        set => _directory!.EnumerateFilesFault = value;
    }

    /// <summary>
    /// When set, every <c>Directory.EnumerateDirectories(path)</c> for which it returns an exception throws it instead
    /// of listing.
    /// </summary>
    public Func<string, Exception?>? EnumerateDirectoriesFault
    {
        get => _directory!.EnumerateDirectoriesFault;
        set => _directory!.EnumerateDirectoriesFault = value;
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

        public Func<string, Exception?>? CreateFault { get; set; }

        public override FileSystemStream Create(string path) => Create(path, 4096);

        public override FileSystemStream Create(string path, int bufferSize) => Create(path, bufferSize, FileOptions.None);

        public override FileSystemStream Create(string path, int bufferSize, FileOptions options)
        {
            return CreateFault?.Invoke(path) is { } fault ? throw fault : base.Create(path, bufferSize, options);
        }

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

        public Func<string, Exception?>? EnumerateFilesFault { get; set; }

        public Func<string, Exception?>? EnumerateDirectoriesFault { get; set; }

        public Action<string?>? BeforeExists { get; set; }

        public Action<string>? BeforeCreate { get; set; }

        public override IDirectoryInfo CreateDirectory(string path)
        {
            BeforeCreate?.Invoke(path);
            return base.CreateDirectory(path);
        }

        public override bool Exists(string? path)
        {
            BeforeExists?.Invoke(path);
            return base.Exists(path);
        }

        public override IEnumerable<string> EnumerateDirectories(string path)
        {
            return EnumerateDirectoriesFault?.Invoke(path) is { } fault ? throw fault : base.EnumerateDirectories(path);
        }

        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern)
        {
            return EnumerateFilesFault?.Invoke(path) is { } fault ? throw fault : base.EnumerateFiles(path, searchPattern);
        }

        public override IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption)
        {
            return EnumerateFilesFault?.Invoke(path) is { } fault ? throw fault : base.EnumerateFiles(path, searchPattern, searchOption);
        }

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