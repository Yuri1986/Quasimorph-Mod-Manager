using System.Runtime.InteropServices.Marshalling;

using QMM.Tests.E2E.Support.Abstractions;

namespace QMM.Tests.E2E.Support.Services;

/// <summary>
/// The drag source of <see cref="ShellFileDrag" />, which behaves like Explorer's: the drag goes on while the left
/// mouse button is held, drops where the button is released and stops on Esc. <see cref="Abort" /> stops a drag that
/// never ends, so a broken drop fails the test instead of hanging it. Counts what the drag loop asked, for the failure
/// message.
/// </summary>
[GeneratedComClass]
internal sealed partial class MouseDropSource : IOleDropSource
{
    private const uint LeftButton = 0x0001;
    private const int Continue = 0;
    private const int Drop = 0x00040100;
    private const int Cancel = 0x00040101;
    private const int UseDefaultCursors = 0x00040102;

    private volatile bool _aborted;
    private int _questions;
    private int _feedbacks;
    private uint _lastEffect;

    /// <summary>
    /// Ends the drag without a drop the next time the drag loop asks.
    /// </summary>
    public void Abort() => _aborted = true;

    /// <summary>
    /// What the drag loop asked and the last effect a window under the cursor offered.
    /// </summary>
    public string Describe() =>
        $"the drag loop asked {Volatile.Read(ref _questions)} times whether to go on, gave {Volatile.Read(ref _feedbacks)} feedbacks, last effect {Volatile.Read(ref _lastEffect)}";

    public int QueryContinueDrag(int escapePressed, uint keyState)
    {
        Interlocked.Increment(ref _questions);
        return escapePressed != 0 || _aborted ? Cancel : (keyState & LeftButton) == 0 ? Drop : Continue;
    }

    public int GiveFeedback(uint effect)
    {
        Interlocked.Increment(ref _feedbacks);
        Volatile.Write(ref _lastEffect, effect);
        return UseDefaultCursors;
    }
}