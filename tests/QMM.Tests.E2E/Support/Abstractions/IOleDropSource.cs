using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace QMM.Tests.E2E.Support.Abstractions;

/// <summary>
/// OLE's <c>IDropSource</c>: what <c>DoDragDrop</c> asks the source of a drag while it runs, whether to go on, drop or
/// cancel, and which cursor to show. Used by <see cref="Services.ShellFileDrag" />, which drags a file the way Explorer
/// does.
/// </summary>
[GeneratedComInterface]
[Guid("00000121-0000-0000-C000-000000000046")]
internal partial interface IOleDropSource
{
    /// <summary>
    /// Called by the drag loop on every input message: S_OK to go on, DRAGDROP_S_DROP to drop, DRAGDROP_S_CANCEL to stop.
    /// </summary>
    [PreserveSig]
    int QueryContinueDrag(int escapePressed, uint keyState);

    /// <summary>
    /// Called while over a target: DRAGDROP_S_USEDEFAULTCURSORS keeps OLE's own cursors.
    /// </summary>
    [PreserveSig]
    int GiveFeedback(uint effect);
}