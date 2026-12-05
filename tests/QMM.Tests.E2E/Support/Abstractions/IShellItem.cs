using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;

namespace QMM.Tests.E2E.Support.Abstractions;

/// <summary>
/// The shell's <c>IShellItem</c>, only up to its first method: <c>BindToHandler</c> with <c>BHID_DataObject</c> gives the
/// same data object (with <c>CF_HDROP</c>) that Explorer hands to <c>DoDragDrop</c> when a person drags the file.
/// </summary>
[GeneratedComInterface]
[Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
internal partial interface IShellItem
{
    /// <summary>
    /// Creates a handler of the item, here its <c>IDataObject</c>.
    /// </summary>
    [PreserveSig]
    int BindToHandler(nint bindContext, in Guid handler, in Guid interfaceId, out nint result);
}