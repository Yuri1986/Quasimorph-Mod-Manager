using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Drags a file onto a window and drops it, as a person dragging it from Explorer does: the test process becomes the
/// drag source with the shell's own data object for the file (<c>CF_HDROP</c>, from <c>IShellItem</c>), runs OLE's real
/// <c>DoDragDrop</c> loop, and moves the real cursor into the window, so the target receives <c>DragEnter</c>,
/// <c>DragOver</c> and <c>Drop</c> through the drop target it registered with Windows (for QMM: Avalonia's). Only the
/// mouse button is left out: UI Automation can't drag between processes, so the source decides when to let go.
/// </summary>
/// <remarks>
/// The nested <c>NativeMethods</c> class holds the <c>static partial</c> P/Invoke declarations that
/// <c>[LibraryImport]</c> requires: see docs/solid-exceptions.md, "ShellFileDrag".
/// </remarks>
[SupportedOSPlatform("windows")]
public sealed partial class ShellFileDrag(nint window)
{
    private const uint DropEffectCopy = 1;
    private const int DragDropDropped = 0x00040100;
    private const int Steps = 10;

    private static readonly Guid DataObjectHandler = new("B8C0BD9F-ED24-455c-83E6-D5390C4FE8C4");
    private static readonly Guid DataObjectInterface = new("0000010e-0000-0000-C000-000000000046");
    private static readonly Guid ShellItemInterface = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Hover = TimeSpan.FromMilliseconds(500);

    private readonly nint _window = window;

    /// <summary>
    /// Drags <paramref name="path" /> from near the top left corner of the window to its middle, and drops it there.
    /// What the window does with it is up to the test to check.
    /// </summary>
    /// <exception cref="InvalidOperationException">When Windows ended the drag without a drop.</exception>
    public Task DropAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // DoDragDrop needs OLE on a single-threaded apartment, and blocks it until the drop.
        var thread = new Thread(() =>
        {
            try
            {
                Drag(path);
                finished.SetResult();
            }
            catch (Exception exception)
            {
                finished.SetException(exception);
            }
        })
        {
            IsBackground = true,
            Name = "ShellFileDrag",
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return finished.Task;
    }

    private void Drag(string path)
    {
        Check(NativeMethods.OleInitialize(0), "OleInitialize");
        try
        {
            if (!NativeMethods.GetWindowRect(_window, out var bounds))
            {
                throw new InvalidOperationException($"Window {_window} has no rectangle (error {Marshal.GetLastPInvokeError()}).");
            }

            Check(NativeMethods.SHCreateItemFromParsingName(path, 0, ShellItemInterface, out var item), "SHCreateItemFromParsingName");
            Check(item.BindToHandler(0, DataObjectHandler, DataObjectInterface, out var dataObject), "BindToHandler(BHID_DataObject)");
            try
            {
                var source = new ScriptedDropSource();
                var from = (X: bounds.Left + 40, Y: bounds.Top + 60);
                var to = (X: (bounds.Left + bounds.Right) / 2, Y: (bounds.Top + bounds.Bottom) / 2);
                NativeMethods.SetCursorPos(from.X, from.Y);
                var mover = Task.Run(() => MoveAndRelease(from, to, source));
                var result = NativeMethods.DoDragDrop(dataObject, source, DropEffectCopy, out var effect);
                mover.Wait();
                if (result != DragDropDropped)
                {
                    throw new InvalidOperationException(
                        $"Dragging {path} ended with 0x{result:X8} (effect {effect}) instead of a drop.");
                }
            }
            finally
            {
                Marshal.Release(dataObject);
            }
        }
        finally
        {
            NativeMethods.OleUninitialize();
        }
    }

    // Each cursor move is a mouse message for the drag loop, which then asks the source and tells the window under the
    // cursor; the last move after Release makes it ask once more and drop.
    private static async Task MoveAndRelease((int X, int Y) from, (int X, int Y) to, ScriptedDropSource source)
    {
        await Task.Delay(StepDelay);
        for (var step = 1; step <= Steps; step++)
        {
            NativeMethods.SetCursorPos(from.X + ((to.X - from.X) * step / Steps), from.Y + ((to.Y - from.Y) * step / Steps));
            await Task.Delay(StepDelay);
        }

        await Task.Delay(Hover);
        NativeMethods.SetCursorPos(to.X + 1, to.Y);
        await Task.Delay(StepDelay);
        source.Release();
        // One move is enough for the drag loop to ask again; a few more in case Windows coalesced it.
        for (var nudge = 0; nudge < 5; nudge++)
        {
            NativeMethods.SetCursorPos(to.X + (nudge % 2), to.Y);
            await Task.Delay(StepDelay);
        }
    }

    private static void Check(int result, string call)
    {
        if (result < 0)
        {
            throw new InvalidOperationException($"{call} failed with 0x{result:X8}.");
        }
    }

    private static partial class NativeMethods
    {
        [LibraryImport("ole32.dll")]
        internal static partial int OleInitialize(nint reserved);

        [LibraryImport("ole32.dll")]
        internal static partial void OleUninitialize();

        [LibraryImport("ole32.dll")]
        internal static partial int DoDragDrop(
            nint dataObject,
            [MarshalAs(UnmanagedType.Interface)] IOleDropSource dropSource,
            uint okEffects,
            out uint effect);

        [LibraryImport("shell32.dll", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial int SHCreateItemFromParsingName(
            string path,
            nint bindContext,
            in Guid interfaceId,
            [MarshalAs(UnmanagedType.Interface)] out IShellItem item);

        [LibraryImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool GetWindowRect(nint window, out WindowRect rect);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetCursorPos(int x, int y);

        [StructLayout(LayoutKind.Sequential)]
        internal struct WindowRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }
}