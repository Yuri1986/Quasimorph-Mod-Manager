using System.Globalization;
using System.IO.Abstractions;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

using QMM.Core.Trash.Abstractions;
using QMM.Core.Trash.Exceptions;

namespace QMM.Platform.Windows.Trash.Services;

/// <summary>
/// <see cref="ISystemTrash" /> for the Windows Recycle Bin, through <c>SHFileOperationW</c>.
/// </summary>
/// <remarks>
/// The nested <c>NativeMethods</c> class holds the <c>static partial</c> P/Invoke declaration that
/// <c>[LibraryImport]</c> requires: see docs/solid-exceptions.md, "WindowsRecycleBin" (approved by the maintainer, 2026-11-29).
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed partial class WindowsRecycleBin : ISystemTrash
{
    private const uint FoDelete = 0x0003;
    private const ushort FofSilent = 0x0004;
    private const ushort FofNoConfirmation = 0x0010;
    private const ushort FofAllowUndo = 0x0040;
    private const ushort FofNoErrorUi = 0x0400;

    // Asks before deleting permanently, which SHFileOperation does when a drive's Recycle Bin is switched off.
    private const ushort FofWantNukeWarning = 0x4000;

    private readonly IFileSystem _fileSystem;

    public WindowsRecycleBin(IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public string Name => "Recycle Bin";

    /// <inheritdoc />
    public Task MoveToTrashAsync(string path, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        var fullPath = _fileSystem.Path.TrimEndingDirectorySeparator(_fileSystem.Path.GetFullPath(path));

        // SHFileOperation blocks while it works, and asking a drive for its type may block on a slow drive, so keep
        // both off the caller's (UI) thread.
        return Task.Run(
            () =>
            {
                EnsureDriveHasRecycleBin(fullPath);
                Recycle(fullPath);
            },
            cancellationToken);
    }

    private void EnsureDriveHasRecycleBin(string fullPath)
    {
        var root = _fileSystem.Path.GetPathRoot(fullPath);
        if (string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal))
        {
            throw new SystemTrashException($"{fullPath} is on a network share, which has no Recycle Bin.");
        }

        var driveType = _fileSystem.DriveInfo.New(root).DriveType;
        if (driveType is not (DriveType.Fixed or DriveType.Removable))
        {
            // SHFileOperation would delete permanently without asking on such a drive.
            throw new SystemTrashException(string.Create(
                CultureInfo.InvariantCulture,
                $"{fullPath} is on a {driveType} drive, which has no Recycle Bin."));
        }
    }

    private static void Recycle(string fullPath)
    {
        // pFrom is a list of paths ended by an extra null character.
        var from = Marshal.StringToHGlobalUni(fullPath + "\0\0");
        try
        {
            var operation = new NativeMethods.ShFileOpStruct
            {
                Func = FoDelete,
                From = from,
                Flags = (ushort)(FofAllowUndo | FofNoConfirmation | FofNoErrorUi | FofSilent | FofWantNukeWarning),
            };
            var result = NativeMethods.SHFileOperationW(ref operation);
            if (result != 0)
            {
                throw new SystemTrashException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"SHFileOperation failed with code 0x{result:X}."));
            }

            if (operation.AnyOperationsAborted != 0)
            {
                throw new SystemTrashException("Moving to the Recycle Bin was cancelled.");
            }
        }
        finally
        {
            Marshal.FreeHGlobal(from);
        }
    }

    private static partial class NativeMethods
    {
        [LibraryImport("shell32.dll")]
        internal static partial int SHFileOperationW(ref ShFileOpStruct fileOp);

        // SHFILEOPSTRUCTW with natural packing (64-bit). The strings are passed as pointers so the struct stays
        // blittable.
        [StructLayout(LayoutKind.Sequential)]
        internal struct ShFileOpStruct
        {
            public nint Hwnd;
            public uint Func;
            public nint From;
            public nint To;
            public ushort Flags;
            public int AnyOperationsAborted;
            public nint NameMappings;
            public nint ProgressTitle;
        }
    }
}