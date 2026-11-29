using QMM.Core.Import.Abstractions;
using QMM.Core.Import.Models;
using QMM.Core.Installation.Abstractions;

namespace QMM.Core.Import.Services;

/// <summary>
/// <see cref="IImportModSourceFactory" /> that creates an <see cref="ImportedModSource" />.
/// </summary>
public sealed class ImportModSourceFactory : IImportModSourceFactory
{
    /// <inheritdoc />
    public IModSource Create(ImportPackage package, FoundModRoot root)
    {
        ArgumentNullException.ThrowIfNull(package);
        ArgumentNullException.ThrowIfNull(root);
        return new ImportedModSource(root.Path, package.Source);
    }
}