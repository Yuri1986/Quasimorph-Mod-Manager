using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="ILibrarySelectionFactory" /> creating a <see cref="LibrarySelection" />. Holds no state, so it is
/// transient.
/// </summary>
public sealed class LibrarySelectionFactory : ILibrarySelectionFactory
{
    /// <inheritdoc />
    public ILibrarySelection Create(ModListViewModel inactive, ModListViewModel active) =>
        new LibrarySelection(inactive, active);
}