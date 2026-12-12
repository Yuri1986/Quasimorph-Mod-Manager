using System.Collections.ObjectModel;

using QMM.App.Library.ViewModels;

namespace QMM.App.Library.Abstractions;

/// <summary>
/// A library list as its sort menu sees it: the rows it shows, the order it puts them in, and the menu it shows above
/// them. The composition root picks the list: the Inactive list (issue #177). Use it on the UI thread.
/// </summary>
public interface ISortableModList
{
    /// <summary>
    /// The rows that match the search, in list order; changes whenever a scan, an edit or the ordering changes them.
    /// </summary>
    ObservableCollection<ModRowViewModel> Rows { get; }

    /// <summary>
    /// The sort menu shown above the list; <see langword="null" /> hides it.
    /// </summary>
    InactiveSortViewModel? Sort { get; set; }

    /// <summary>
    /// Puts the rows in the order <paramref name="ordering" /> returns from now on, and shows them so at once.
    /// <see langword="null" /> goes back to the order the library gives them in.
    /// </summary>
    void SetOrdering(Func<IReadOnlyList<ModRowViewModel>, IReadOnlyList<ModRowViewModel>>? ordering);
}