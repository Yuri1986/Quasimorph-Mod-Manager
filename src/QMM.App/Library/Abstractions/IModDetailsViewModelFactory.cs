using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Creates the details panel of a library.
/// </summary>
public interface IModDetailsViewModelFactory
{
    /// <summary>
    /// Creates the details panel for the library <paramref name="host" />. The caller owns (and disposes) it.
    /// </summary>
    ModDetailsViewModel Create(IModDetailsHost host);
}