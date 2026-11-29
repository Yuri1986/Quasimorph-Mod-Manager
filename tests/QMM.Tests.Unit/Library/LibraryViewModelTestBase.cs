using QMM.App.Library.ViewModels;
using QMM.Core.Library.Models;
using QMM.Tests.Common.Library.Services;
using QMM.Tests.Common.Shell.Services;

namespace QMM.Tests.Unit.Library;

/// <summary>
/// A library view model over fakes, refreshed once with a fixture.
/// </summary>
public abstract class LibraryViewModelTestBase
{
    protected MainWindowViewModelBuilder Builder { get; } = new();

    protected LibraryFixture Fixture { get; } = new();

    protected async Task<LibraryViewModel> RefreshedLibrary(LibrarySnapshot snapshot)
    {
        Builder.UseLibrary(snapshot);
        var library = Builder.BuildLibrary();
        await library.RefreshCommand.ExecuteAsync(null);
        return library;
    }

    protected static ModRowViewModel Row(LibraryViewModel library, string folder) =>
        library.Mods.Single(row => row.Folder == folder);

    protected static string Folders(LibraryViewModel library) => string.Join(",", library.Mods.Select(row => row.Folder));

    protected string FileOrder() => string.Join(",", Builder.ModPrefs.Current!.Order);
}