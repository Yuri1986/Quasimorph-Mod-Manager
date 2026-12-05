using System.Runtime.InteropServices.Marshalling;

using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// The drag source of <see cref="ShellFileDrag" />: instead of watching a real mouse button, it keeps the drag going
/// until <see cref="Release" /> is called, and then drops on whatever window is under the cursor. Esc cancels.
/// </summary>
[GeneratedComClass]
internal sealed partial class ScriptedDropSource : IOleDropSource
{
    private const int Continue = 0;
    private const int Drop = 0x00040100;
    private const int Cancel = 0x00040101;
    private const int UseDefaultCursors = 0x00040102;

    private volatile bool _released;

    /// <summary>
    /// Lets go of the drag: the next time the drag loop asks, the file is dropped.
    /// </summary>
    public void Release() => _released = true;

    public int QueryContinueDrag(int escapePressed, uint keyState) =>
        escapePressed != 0 ? Cancel : _released ? Drop : Continue;

    public int GiveFeedback(uint effect) => UseDefaultCursors;
}