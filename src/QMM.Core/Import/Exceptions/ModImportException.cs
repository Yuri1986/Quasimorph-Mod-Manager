using QMM.Core.Import.Models;

namespace QMM.Core.Import.Exceptions;

/// <summary>
/// An archive or folder can't be imported. The message says why in plain words; nothing was installed.
/// </summary>
public sealed class ModImportException : Exception
{
    public ModImportException()
    {
    }

    public ModImportException(string message)
        : base(message)
    {
    }

    public ModImportException(string message, ModImportFailure reason)
        : base(message)
    {
        Reason = reason;
    }

    public ModImportException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>
    /// Why the import failed; <see cref="ModImportFailure.Other" /> unless the thrower set a reason.
    /// </summary>
    public ModImportFailure Reason { get; }
}