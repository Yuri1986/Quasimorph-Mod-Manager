using QMM.Platform.Linux.Host.Services;
using QMM.Platform.Linux.Trash.Services;
using QMM.Tests.Common.Host.Services;

namespace QMM.Tests.Unit.Trash.WhenUsingFreedesktopTrash;

/// <summary>
/// A <see cref="FreedesktopHomeTrash" /> whose <c>XDG_DATA_HOME</c> is a folder in the fake file system.
/// </summary>
public abstract class FreedesktopTrashTestBase : TrashTestBase
{
    protected FreedesktopTrashTestBase()
    {
        DataHome = FileSystem.Path.Combine(Root, "data");
        Environment = new FakeSystemEnvironment().WithVariable("XDG_DATA_HOME", DataHome);
    }

    protected string DataHome { get; }

    protected FakeSystemEnvironment Environment { get; }

    protected FreedesktopHomeTrash Trash => new(FileSystem, new XdgDirectories(Environment), Clock);

    protected string TrashFiles(string name) => FileSystem.Path.Combine(DataHome, "Trash", "files", name);

    protected string TrashInfo(string name) =>
        FileSystem.Path.Combine(DataHome, "Trash", "info", name + ".trashinfo");
}