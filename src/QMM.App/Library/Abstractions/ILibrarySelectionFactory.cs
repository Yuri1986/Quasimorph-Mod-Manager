using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Creates the selection of a library.
/// </summary>
public interface ILibrarySelectionFactory
{
    /// <summary>
    /// Creates the selection across <paramref name="inactive" /> and <paramref name="active" />. The caller owns (and
    /// disposes) it.
    /// </summary>
    /// <param name="inactive">The Inactive list.</param>
    /// <param name="active">The Active list.</param>
    /// <returns>The selection, which listens to both lists until disposed.</returns>
    ILibrarySelection Create(ModListViewModel inactive, ModListViewModel active);
}