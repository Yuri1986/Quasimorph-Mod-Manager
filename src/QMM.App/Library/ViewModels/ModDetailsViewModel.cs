using Avalonia.Media.Imaging;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.ModBackups.Abstractions;
using QMM.App.Removal.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Authors.Abstractions;
using QMM.Core.Authors.Models;
using QMM.Core.Library.Abstractions;
using QMM.Core.Library.Models;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// The details panel: the mod the library selected last, its preview image, its author, and the panel's actions (Open
/// folder, Source page, Back up, Keep this copy, Remove). The library creates it through <see cref="IModDetailsViewModelFactory" />,
/// tells it which row to show, and disposes it with itself (it owns the shown image).
/// </summary>
public sealed partial class ModDetailsViewModel : ObservableObject, IDisposable
{
    // The details panel shows the thumbnail with Uniform and DownOnly in a 172-pixel-high box as wide as the panel (at
    // least 260 pixels, about 345 in the default 1280-pixel window, minus 32 of margins): scaled down to fit, never
    // enlarged. Decoding at 480 pixels wide keeps a wide preview sharp at the usual widths and at 125-150 % display
    // scaling, without decoding a large Workshop preview at full size.
    private const int ThumbnailWidth = 480;

    /// <summary>
    /// The author line while the lookup runs.
    /// </summary>
    public const string AuthorLookingUpText = "Looking up…";

    /// <summary>
    /// The author line when nobody is named: no Steam creator, GitHub owner or manifest <c>Author</c>.
    /// </summary>
    public const string AuthorUnknownText = "Unknown";

    /// <summary>
    /// The author line for a Steam profile whose name couldn't be read.
    /// </summary>
    public const string AuthorSteamProfileText = "Steam profile";

    private readonly IModDetailsHost _host;
    private readonly IThumbnailLoader _thumbnails;
    private readonly IModPageLinks _pageLinks;
    private readonly IPageOpener _pages;
    private readonly IFolderOpener _folders;
    private readonly IModRemovalWorkflow _removal;
    private readonly IModBackupWorkflow _backup;
    private readonly IModAuthorResolver _authors;
    private readonly ILogger<ModDetailsViewModel> _logger;
    private CancellationTokenSource? _thumbnailLoad;
    private CancellationTokenSource? _authorLoad;
    private string? _thumbnailFolder;

    public ModDetailsViewModel(
        IModDetailsHost host,
        IThumbnailLoader thumbnails,
        IModPageLinks pageLinks,
        IPageOpener pages,
        IFolderOpener folders,
        IModRemovalWorkflow removal,
        IModBackupWorkflow backup,
        IModAuthorResolver authors,
        ILogger<ModDetailsViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(thumbnails);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(removal);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(authors);
        ArgumentNullException.ThrowIfNull(logger);
        _host = host;
        _thumbnails = thumbnails;
        _pageLinks = pageLinks;
        _pages = pages;
        _folders = folders;
        _removal = removal;
        _backup = backup;
        _authors = authors;
        _logger = logger;
    }

    /// <summary>
    /// The mod shown: the row the library selected last, in either list.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(HasSelectedMod),
        nameof(HasWebPage),
        nameof(HasSteamPage),
        nameof(HasDirectWebPage))]
    [NotifyCanExecuteChangedFor(nameof(BackUpSelectedCommand))]
    public partial ModRowViewModel? SelectedMod { get; private set; }

    /// <summary>
    /// The selected mod's preview image, loaded off the UI thread after the selection changes; <see langword="null" />
    /// while it loads and when there is none. The details panel owns (and disposes) it.
    /// </summary>
    [ObservableProperty]
    public partial Bitmap? SelectedThumbnail { get; private set; }

    /// <summary>
    /// Whether the selected mod has a preview image to show: it has a <c>thumbnail.png</c> that could be read (or is
    /// still loading), so the "No preview image" placeholder doesn't flash while it loads.
    /// </summary>
    [ObservableProperty]
    public partial bool HasSelectedThumbnail { get; private set; }

    /// <summary>
    /// The load of the selected mod's thumbnail; completes once it is shown or dropped. For tests.
    /// </summary>
    public Task ThumbnailLoading { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// The selected mod's author as shown: the name, <see cref="AuthorSteamProfileText" /> for a Steam profile without a
    /// readable name, <see cref="AuthorLookingUpText" /> while the lookup runs, or <see cref="AuthorUnknownText" />.
    /// </summary>
    [ObservableProperty]
    public partial string AuthorText { get; private set; } = string.Empty;

    /// <summary>
    /// The author's page (Steam profile, GitHub owner or the manifest's <c>AuthorUrl</c>); <see langword="null" />
    /// when there is none or the lookup still runs.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAuthorPage))]
    public partial Uri? AuthorPage { get; private set; }

    /// <summary>
    /// Whether the author line is a link to <see cref="AuthorPage" />.
    /// </summary>
    public bool HasAuthorPage => AuthorPage is not null;

    /// <summary>
    /// The lookup of the selected mod's author; completes once it is shown or dropped. For tests.
    /// </summary>
    public Task AuthorLoading { get; private set; } = Task.CompletedTask;

    /// <summary>
    /// Whether the details panel shows a mod.
    /// </summary>
    public bool HasSelectedMod => SelectedMod is not null;

    /// <summary>
    /// Whether "Source page" applies: Workshop and GitHub mods.
    /// </summary>
    public bool HasWebPage => SelectedMod is { } row && _pageLinks.WebPage(row.Mod.Source) is not null;

    /// <summary>
    /// Whether "Source page" opens the web page directly: GitHub mods.
    /// </summary>
    public bool HasDirectWebPage => HasWebPage && !HasSteamPage;

    /// <summary>
    /// Whether "Source page" offers "Open in Steam": Workshop mods.
    /// </summary>
    public bool HasSteamPage => SelectedMod is { } row && _pageLinks.SteamClientPage(row.Mod.Source) is not null;

    /// <summary>
    /// Remove: the library's removal of the selected mods (see <see cref="IModDetailsHost.RemoveSelectedCommand" />).
    /// </summary>
    public IAsyncRelayCommand RemoveSelectedCommand => _host.RemoveSelectedCommand;

    /// <summary>
    /// Shows <paramref name="row" />, looks up its author and loads its thumbnail: the bitmap of the same folder stays until the new one
    /// arrives (a rescan reloads it without a blank frame); any other bitmap goes at once. The load of the previous
    /// selection is cancelled, and a bitmap that arrives after the selection moved on is disposed.
    /// </summary>
    public void Show(ModRowViewModel? row)
    {
        var previousFolder = SelectedMod?.Folder;
        SelectedMod = row;

        // The author: the lookup of the previous selection is cancelled. The same folder again (a rescan) keeps the
        // shown author until the new answer arrives, so the line doesn't flash "Looking up…".
        var previousAuthorLoad = _authorLoad;
        _authorLoad = null;
        previousAuthorLoad?.Cancel();
        if (row is null || row.Folder != previousFolder)
        {
            AuthorPage = null;
            AuthorText = row is null ? string.Empty : AuthorLookingUpText;
        }

        if (row is null)
        {
            AuthorLoading = Task.CompletedTask;
        }
        else
        {
            var authorLoad = new CancellationTokenSource();
            _authorLoad = authorLoad;
            AuthorLoading = LoadAuthorAsync(row, authorLoad);
        }

        // Cleared first: a cancelled load checks this field to see that it is no longer the current one.
        var previousLoad = _thumbnailLoad;
        _thumbnailLoad = null;
        previousLoad?.Cancel();
        var path = row?.Mod.ThumbnailPath;
        if (path is null || row!.Folder != _thumbnailFolder)
        {
            ReplaceThumbnail(null);
            HasSelectedThumbnail = path is not null;
        }

        _thumbnailFolder = path is null ? null : row!.Folder;
        if (path is null)
        {
            ThumbnailLoading = Task.CompletedTask;
            return;
        }

        var load = new CancellationTokenSource();
        _thumbnailLoad = load;
        ThumbnailLoading = LoadThumbnailAsync(path, load);
    }

    /// <summary>
    /// Backs up <paramref name="mods" /> through the backup workflow: one mod to a file, several to a folder. Used by the
    /// details panel's Back up and by the rows' context menu.
    /// </summary>
    public Task BackUpAsync(IReadOnlyList<InstalledMod> mods) => _backup.BackUpAsync(mods);

    /// <summary>
    /// Releases the shown thumbnail and cancels the running loads.
    /// </summary>
    public void Dispose() => Show(null);

    private async Task LoadThumbnailAsync(string path, CancellationTokenSource load)
    {
        try
        {
            var bitmap = await _thumbnails.LoadAsync(path, ThumbnailWidth, load.Token);
            if (load != _thumbnailLoad)
            {
                // The selection moved on while the image was decoded.
                bitmap?.Dispose();
                return;
            }

            ReplaceThumbnail(bitmap);
            HasSelectedThumbnail = bitmap is not null;
        }
        catch (OperationCanceledException)
        {
            // The selection moved on before the image was decoded.
        }
        catch (Exception exception)
        {
            // The loader reports unreadable files itself; anything else must not leave a blank box.
            _logger.LogWarning(exception, "Couldn't show the preview image {ThumbnailPath}", path);
            if (load == _thumbnailLoad)
            {
                HasSelectedThumbnail = false;
            }
        }
        finally
        {
            if (_thumbnailLoad == load)
            {
                _thumbnailLoad = null;
            }

            load.Dispose();
        }
    }

    // Shows the author of row, unless the selection moved on before the answer arrived.
    private async Task LoadAuthorAsync(ModRowViewModel row, CancellationTokenSource load)
    {
        try
        {
            var author = (await _authors.ResolveAsync(row.Mod, load.Token)).Author;
            if (load == _authorLoad)
            {
                AuthorText = TextOf(author);
                AuthorPage = author?.ProfilePage;
            }
        }
        catch (OperationCanceledException) when (load.IsCancellationRequested)
        {
            // The selection moved on before the author was found.
        }
        catch (Exception exception)
        {
            // The resolver reports network problems as an unknown author; anything else must not leave "Looking up…".
            _logger.LogWarning(exception, "Couldn't look up the author of {ModFolder}", row.Folder);
            if (load == _authorLoad)
            {
                AuthorText = AuthorUnknownText;
            }
        }
        finally
        {
            if (_authorLoad == load)
            {
                _authorLoad = null;
            }

            load.Dispose();
        }
    }

    private static string TextOf(ModAuthor? author) =>
        author?.Name is { } name
            ? name
            : author?.ProfilePage is not null
            ? AuthorSteamProfileText
            : AuthorUnknownText;

    private void ReplaceThumbnail(Bitmap? bitmap)
    {
        var previous = SelectedThumbnail;
        SelectedThumbnail = bitmap;
        previous?.Dispose();
    }

    /// <summary>
    /// "Open folder".
    /// </summary>
    [RelayCommand]
    private Task OpenFolderAsync() =>
        SelectedMod is { } row ? _folders.OpenAsync(row.Mod.FolderPath, "the mod's folder") : Task.CompletedTask;

    /// <summary>
    /// "Source page" (GitHub) or its "Open in browser" item (Workshop).
    /// </summary>
    [RelayCommand]
    private Task OpenWebPageAsync() =>
        SelectedMod is { } row && _pageLinks.WebPage(row.Mod.Source) is { } page
            ? _pages.OpenAsync(page, "the mod's page")
            : Task.CompletedTask;

    /// <summary>
    /// The author link: opens <see cref="AuthorPage" /> in the browser.
    /// </summary>
    [RelayCommand]
    private Task OpenAuthorPageAsync() =>
        AuthorPage is { } page ? _pages.OpenAsync(page, "the author's page") : Task.CompletedTask;

    /// <summary>
    /// "Source page" → "Open in Steam" (Workshop).
    /// </summary>
    [RelayCommand]
    private Task OpenSteamPageAsync() =>
        SelectedMod is { } row && _pageLinks.SteamClientPage(row.Mod.Source) is { } page
            ? _pages.OpenAsync(page, "the mod's page in Steam")
            : Task.CompletedTask;

    /// <summary>
    /// "Back up...": backs up the selected mods of the list the selection is in (like Remove), or the shown mod.
    /// </summary>
    [RelayCommand(CanExecute = nameof(HasSelectedMod))]
    private Task BackUpSelectedAsync() => BackUpAsync([.. _host.SelectedRows().Select(row => row.Mod)]);

    /// <summary>
    /// The duplicate warning's "Keep this copy": removes the other copies of the selected mod all at once through the
    /// removal workflow (one guard check, one confirmation that lists them, one report), then scans again.
    /// </summary>
    [RelayCommand]
    private async Task KeepThisCopyAsync()
    {
        if (SelectedMod is not { Mod.UniqueModName: { } name } keep)
        {
            return;
        }

        // One guard check and one confirmation for all the other copies.
        var others = _host.Mods.Where(row => row != keep && row.Mod.UniqueModName == name).Select(row => row.Mod).ToList();
        if (others.Count > 0 && await _removal.RemoveAsync(others) > 0)
        {
            await _host.RescanAsync();
        }
    }
}