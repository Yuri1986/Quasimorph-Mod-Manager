using QMM.App.Library.Models;
using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// Computes what each library row shows about its state: active or not and its load position, the status text, the
/// load failure, the ban warning, and the problems (missing dependencies, duplicates, ...).
/// </summary>
public interface IModRowDecorator
{
    /// <summary>
    /// Sets the state, status, warnings and problems of every row in <paramref name="rows" /> from
    /// <paramref name="decoration" />. Problems are checked again against the staged load order when it is known (a
    /// missing dependency depends on which mods are active).
    /// </summary>
    void Decorate(IReadOnlyCollection<ModRowViewModel> rows, ModRowDecoration decoration);
}