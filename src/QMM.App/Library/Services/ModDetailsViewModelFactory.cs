using Microsoft.Extensions.Logging;

using QMM.App.Library.Abstractions;
using QMM.App.Library.ViewModels;
using QMM.App.ModBackups.Abstractions;
using QMM.App.Removal.Abstractions;
using QMM.App.Shell.Abstractions;
using QMM.Core.Authors.Abstractions;
using QMM.Core.Library.Abstractions;

namespace QMM.App.Library.Services;

/// <summary>
/// <see cref="IModDetailsViewModelFactory" /> over the services the details panel uses. Holds no state of its own.
/// </summary>
public sealed class ModDetailsViewModelFactory : IModDetailsViewModelFactory
{
    private readonly IThumbnailLoader _thumbnails;
    private readonly IModPageLinks _pageLinks;
    private readonly IPageOpener _pages;
    private readonly IFolderOpener _folders;
    private readonly IModRemovalWorkflow _removal;
    private readonly IModBackupWorkflow _backup;
    private readonly IModAuthorResolver _authors;
    private readonly ILogger<ModDetailsViewModel> _logger;

    public ModDetailsViewModelFactory(
        IThumbnailLoader thumbnails,
        IModPageLinks pageLinks,
        IPageOpener pages,
        IFolderOpener folders,
        IModRemovalWorkflow removal,
        IModBackupWorkflow backup,
        IModAuthorResolver authors,
        ILogger<ModDetailsViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(thumbnails);
        ArgumentNullException.ThrowIfNull(pageLinks);
        ArgumentNullException.ThrowIfNull(pages);
        ArgumentNullException.ThrowIfNull(folders);
        ArgumentNullException.ThrowIfNull(removal);
        ArgumentNullException.ThrowIfNull(backup);
        ArgumentNullException.ThrowIfNull(authors);
        ArgumentNullException.ThrowIfNull(logger);
        _thumbnails = thumbnails;
        _pageLinks = pageLinks;
        _pages = pages;
        _folders = folders;
        _removal = removal;
        _backup = backup;
        _authors = authors;
        _logger = logger;
    }

    /// <inheritdoc />
    public ModDetailsViewModel Create(IModDetailsHost host) =>
        new(host, _thumbnails, _pageLinks, _pages, _folders, _removal, _backup, _authors, _logger);
}