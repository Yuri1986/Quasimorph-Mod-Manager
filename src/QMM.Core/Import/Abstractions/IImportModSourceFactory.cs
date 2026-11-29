using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;

namespace QMM.Core.Import.Abstractions;

/// <summary>
/// Creates the <see cref="IModSource" /> that installs one mod of an import.
/// </summary>
public interface IImportModSourceFactory
{
    /// <summary>
    /// The source for <paramref name="root" /> of <paramref name="package" />: its folder name is the sanitized
    /// <c>UniqueModName</c> with <c>-2</c>, <c>-3</c>, ... when that name holds a different mod.
    /// </summary>
    IModSource Create(ImportPackage package, FoundModRoot root);
}