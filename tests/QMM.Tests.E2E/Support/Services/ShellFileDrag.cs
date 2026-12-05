using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// Drags a file onto a window and drops it, as a person dragging it out of Explorer does. The test process plays
/// Explorer's part: it shows a small source window, presses the real left mouse button on it, starts OLE's real
/// <c>DoDragDrop</c> with the shell's own data object for the file (<c>CF_HDROP</c>, from <c>IShellItem</c>), moves the
/// real cursor into the target window and releases the button there (<c>SendInput</c>). The target gets
/// <c>DragEnter</c>, <c>DragOver</c> and <c>Drop</c> through the drop target it registered with Windows (for QMM:
/// Avalonia's). UI Automation can't drag between processes, which is why the test drives the mouse itself.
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
    private const int Steps = 12;
    private const int SourceWidth = 160;
    private const int SourceHeight = 40;

    private static readonly Guid DataObjectHandler = new("B8C0BD9F-ED24-455c-83E6-D5390C4FE8C4");
    private static readonly Guid DataObjectInterface = new("0000010e-0000-0000-C000-000000000046");
    private static readonly Guid ShellItemInterface = new("43826d1e-e718-42ee-bc55-a1e261c37bfe");
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(50);
    private static readonly TimeSpan Hover = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan DropTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(60);

    private readonly nint _window = window;

    /// <summary>
    /// Drags <paramref name="path" /> from a source window near the bottom right corner of the target window to the
    /// target's middle, and drops it there. What the target does with it is up to the test to check.
    /// </summary>
    /// <exception cref="InvalidOperationException">When Windows ended the drag without a drop.</exception>
    /// <exception cref="TimeoutException">When the drag didn't end within a minute.</exception>
    public Task DropAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var finished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // DoDragDrop needs OLE on a single-threaded apartment, and blocks it until the drag ends.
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
        return finished.Task.WaitAsync(Limit);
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
            var sourceWindow = NativeMethods.CreateWindowExW(
                NativeMethods.TopmostToolWindow,
                "BUTTON",
                "QMM E2E drag source",
                NativeMethods.VisiblePopup,
                bounds.Right - SourceWidth - 40,
                bounds.Bottom - SourceHeight - 60,
                SourceWidth,
                SourceHeight,
                0,
                0,
                0,
                0);
            if (sourceWindow == 0)
            {
                throw new InvalidOperationException($"Could not create the drag source window (error {Marshal.GetLastPInvokeError()}).");
            }

            try
            {
                var from = (X: bounds.Right - (SourceWidth / 2) - 40, Y: bounds.Bottom - (SourceHeight / 2) - 60);
                var to = (X: (bounds.Left + bounds.Right) / 2, Y: (bounds.Top + bounds.Bottom) / 2);
                // Something else (a console window, a closed dialog's leftover) may cover the target: raise it, without
                // activating it, and check that the drop point shows it.
                NativeMethods.SetWindowPos(_window, NativeMethods.Topmost, 0, 0, 0, 0, NativeMethods.NoMoveSizeActivate);
                NativeMethods.SetWindowPos(_window, NativeMethods.NotTopmost, 0, 0, 0, 0, NativeMethods.NoMoveSizeActivate);
                Thread.Sleep(Hover);
                if (CoveringWindow(_window, to) is { } before)
                {
                    throw new InvalidOperationException($"The drop point {to} shows {before}, not the target window.");
                }

                // The button goes down on the source window, as on a file in Explorer, before the drag starts.
                MoveMouse(from.X, from.Y);
                SendMouse(NativeMethods.LeftDown);
                WaitForLeftButtonDown();

                var source = new MouseDropSource();
                using var ended = new ManualResetEventSlim();
                var mover = Task.Run(() => MoveAndRelease(_window, from, to, source, ended));
                var result = NativeMethods.DoDragDrop(dataObject, source, DropEffectCopy, out var effect);
                ended.Set();
                if (mover.Result is { } covering)
                {
                    throw new InvalidOperationException(
                        $"The drop point {to} showed {covering} when the button was to be released, so the drag was cancelled; {source.Describe()}.");
                }

                if (result != DragDropDropped)
                {
                    throw new InvalidOperationException(
                        $"Dragging {path} ended with 0x{result:X8} (effect {effect}) instead of a drop; {source.Describe()}.");
                }

                // For the test's output, in case the target got the drop but did nothing with it.
                Console.WriteLine($"Dropped {path} with effect {effect}; {source.Describe()}.");
            }
            finally
            {
                SendMouse(NativeMethods.LeftUp);
                // Clicking the source window made this process the foreground one. Hand it back to the target while
                // that is still allowed: otherwise Windows activates the next window, and on the runner that is the
                // console of the runner itself, where the next test's keystrokes (Ctrl+C) would end the job.
                NativeMethods.SetForegroundWindow(_window);
                NativeMethods.DestroyWindow(sourceWindow);
                Marshal.Release(dataObject);
            }

            if (NativeMethods.GetForegroundWindow() != _window)
            {
                throw new InvalidOperationException("The target window didn't get the foreground back after the drop.");
            }
        }
        finally
        {
            NativeMethods.OleUninitialize();
        }
    }

    // The drag loop reads this thread's key state, which only changes when the thread takes the button-down message out
    // of its queue: without this pump the loop sees no button and drops at once, on the source window.
    private static void WaitForLeftButtonDown()
    {
        var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        while (NativeMethods.GetKeyState(NativeMethods.LeftButtonKey) >= 0)
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new InvalidOperationException("The left mouse button never went down on the drag source window.");
            }

            while (NativeMethods.PeekMessageW(out var message, 0, 0, 0, NativeMethods.RemoveMessage))
            {
                NativeMethods.TranslateMessage(message);
                NativeMethods.DispatchMessageW(message);
            }

            Thread.Sleep(10);
        }
    }

    // Moves the cursor into the target in steps, hovers, and releases the button. If another window shows at the drop
    // point, or the drag loop still runs after the release, the source aborts the drag and a few more moves make the
    // loop ask again. Returns the covering window, if any.
    private static async Task<string?> MoveAndRelease(
        nint target,
        (int X, int Y) from,
        (int X, int Y) to,
        MouseDropSource source,
        ManualResetEventSlim ended)
    {
        await Task.Delay(StepDelay);
        for (var step = 1; step <= Steps; step++)
        {
            MoveMouse(from.X + ((to.X - from.X) * step / Steps), from.Y + ((to.Y - from.Y) * step / Steps));
            await Task.Delay(StepDelay);
        }

        for (var nudge = 1; nudge <= 4; nudge++)
        {
            MoveMouse(to.X + (nudge * 2), to.Y);
            await Task.Delay(Hover / 4);
        }

        MoveMouse(to.X, to.Y);
        await Task.Delay(StepDelay);
        var covering = CoveringWindow(target, to);
        if (covering is not null)
        {
            source.Abort();
        }

        SendMouse(NativeMethods.LeftUp);
        if (!ended.Wait(DropTimeout))
        {
            source.Abort();
            for (var nudge = 0; nudge < 20 && !ended.IsSet; nudge++)
            {
                MoveMouse(to.X + (nudge % 2), to.Y);
                await Task.Delay(StepDelay);
            }
        }

        return covering;
    }

    // The top-level window at the point when it isn't the target: its class and title, for the failure message.
    private static string? CoveringWindow(nint target, (int X, int Y) point)
    {
        var root = NativeMethods.GetAncestor(NativeMethods.WindowFromPoint(new NativeMethods.Point { X = point.X, Y = point.Y }), NativeMethods.RootAncestor);
        if (root == target)
        {
            return null;
        }

        var className = new char[256];
        var title = new char[256];
        var classLength = NativeMethods.GetClassNameW(root, className, className.Length);
        var titleLength = NativeMethods.GetWindowTextW(root, title, title.Length);
        return $"window {root} of class '{new string(className, 0, Math.Max(classLength, 0))}' titled '{new string(title, 0, Math.Max(titleLength, 0))}'";
    }

    private static void MoveMouse(int x, int y)
    {
        // Absolute coordinates are normalized to 0..65535 over the primary screen.
        var width = Math.Max(NativeMethods.GetSystemMetrics(NativeMethods.ScreenWidth) - 1, 1);
        var height = Math.Max(NativeMethods.GetSystemMetrics(NativeMethods.ScreenHeight) - 1, 1);
        SendMouse(NativeMethods.Move | NativeMethods.Absolute, (x * 65535) / width, (y * 65535) / height);
    }

    private static void SendMouse(uint flags, int dx = 0, int dy = 0)
    {
        var input = new NativeMethods.Input
        {
            Type = NativeMethods.InputMouse,
            Mouse = new NativeMethods.MouseInput { X = dx, Y = dy, Flags = flags },
        };
        if (NativeMethods.SendInput(1, [input], Marshal.SizeOf<NativeMethods.Input>()) != 1)
        {
            throw new InvalidOperationException($"SendInput failed (error {Marshal.GetLastPInvokeError()}).");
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
        internal const uint InputMouse = 0;
        internal const uint Move = 0x0001;
        internal const uint LeftDown = 0x0002;
        internal const uint LeftUp = 0x0004;
        internal const uint Absolute = 0x8000;
        internal const int ScreenWidth = 0;
        internal const int ScreenHeight = 1;
        internal const uint TopmostToolWindow = 0x00000008 | 0x00000080;
        internal const uint VisiblePopup = 0x80000000 | 0x10000000;
        internal const uint RootAncestor = 2;
        internal const int LeftButtonKey = 0x01;
        internal const uint RemoveMessage = 0x0001;
        internal const uint NoMoveSizeActivate = 0x0001 | 0x0002 | 0x0010;
        internal static readonly nint Topmost = -1;
        internal static readonly nint NotTopmost = -2;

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

        [LibraryImport("user32.dll", SetLastError = true, StringMarshalling = StringMarshalling.Utf16)]
        internal static partial nint CreateWindowExW(
            uint exStyle,
            string className,
            string windowName,
            uint style,
            int x,
            int y,
            int width,
            int height,
            nint parent,
            nint menu,
            nint instance,
            nint parameter);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool DestroyWindow(nint window);

        [LibraryImport("user32.dll")]
        internal static partial int GetSystemMetrics(int index);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetWindowPos(nint window, nint insertAfter, int x, int y, int width, int height, uint flags);

        [LibraryImport("user32.dll")]
        internal static partial nint WindowFromPoint(Point point);

        [LibraryImport("user32.dll")]
        internal static partial short GetKeyState(int key);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool SetForegroundWindow(nint window);

        [LibraryImport("user32.dll")]
        internal static partial nint GetForegroundWindow();

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool PeekMessageW(out Message message, nint window, uint first, uint last, uint remove);

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static partial bool TranslateMessage(in Message message);

        [LibraryImport("user32.dll")]
        internal static partial nint DispatchMessageW(in Message message);

        [LibraryImport("user32.dll")]
        internal static partial nint GetAncestor(nint window, uint flags);

        [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial int GetClassNameW(nint window, [Out] char[] name, int size);

        [LibraryImport("user32.dll", StringMarshalling = StringMarshalling.Utf16)]
        internal static partial int GetWindowTextW(nint window, [Out] char[] text, int size);

        [LibraryImport("user32.dll", SetLastError = true)]
        internal static partial uint SendInput(uint count, [In] Input[] inputs, int size);

        [StructLayout(LayoutKind.Sequential)]
        internal struct WindowRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct Point
        {
            public int X;
            public int Y;
        }

        // MSG.
        [StructLayout(LayoutKind.Sequential)]
        internal struct Message
        {
            public nint Window;
            public uint Id;
            public nuint WParam;
            public nint LParam;
            public uint Time;
            public Point Position;
            public uint Private;
        }

        // INPUT holding a MOUSEINPUT: natural packing puts the union at 8 on 64-bit (40 bytes in all), at 4 on 32-bit.
        [StructLayout(LayoutKind.Sequential)]
        internal struct Input
        {
            public uint Type;
            public MouseInput Mouse;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MouseInput
        {
            public int X;
            public int Y;
            public uint MouseData;
            public uint Flags;
            public uint Time;
            public nint ExtraInfo;
        }
    }
}