using Avalonia.Platform.Storage;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;

namespace QMM.App.Dialogs.Services;

/// <summary>
/// <see cref="IFilePickerService" /> over the owner window's <see cref="IStorageProvider" />.
/// </summary>
public sealed class AvaloniaFilePickerService : IFilePickerService
{
    private readonly IWindowOwnerProvider _owners;

    public AvaloniaFilePickerService(IWindowOwnerProvider owners)
    {
        ArgumentNullException.ThrowIfNull(owners);
        _owners = owners;
    }

    /// <inheritdoc />
    public async Task<string?> PickFolderAsync(string title, string? startFolder = null)
    {
        if (_owners.GetOwner()?.StorageProvider is not { CanPickFolder: true } provider)
        {
            return null;
        }

        var options = new FolderPickerOpenOptions { Title = title, AllowMultiple = false };
        if (!string.IsNullOrEmpty(startFolder))
        {
            options.SuggestedStartLocation = await provider.TryGetFolderFromPathAsync(startFolder);
        }

        var folders = await provider.OpenFolderPickerAsync(options);
        return folders.Count > 0 ? folders[0].TryGetLocalPath() : null;
    }

    /// <inheritdoc />
    public async Task<string?> PickFileAsync(string title, IReadOnlyList<FilePickerFilter> filters)
    {
        var files = await OpenAsync(title, filters, FileCount.One);
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> PickFilesAsync(string title, IReadOnlyList<FilePickerFilter> filters)
    {
        var files = await OpenAsync(title, filters, FileCount.Several);
        return [.. files.Select(file => file.TryGetLocalPath()).OfType<string>()];
    }

    private async Task<IReadOnlyList<IStorageFile>> OpenAsync(
        string title,
        IReadOnlyList<FilePickerFilter> filters,
        FileCount selection)
    {
        ArgumentNullException.ThrowIfNull(filters);
        if (_owners.GetOwner()?.StorageProvider is not { CanOpen: true } provider)
        {
            return [];
        }

        var options = new FilePickerOpenOptions
        {
            Title = title,
            AllowMultiple = selection == FileCount.Several,
            FileTypeFilter = filters.Count == 0
                ? null
                : [.. filters.Select(f => new FilePickerFileType(f.Name) { Patterns = f.Patterns })],
        };

        return await provider.OpenFilePickerAsync(options);
    }

    /// <inheritdoc />
    public async Task<string?> SaveFileAsync(string title, string suggestedName, IReadOnlyList<FilePickerFilter> filters)
    {
        ArgumentNullException.ThrowIfNull(filters);
        if (_owners.GetOwner()?.StorageProvider is not { CanSave: true } provider)
        {
            return null;
        }

        var types = filters.Select(f => new FilePickerFileType(f.Name) { Patterns = f.Patterns }).ToList();
        var file = await provider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            FileTypeChoices = types.Count == 0 ? null : types,
            DefaultExtension = filters.Count > 0 && filters[0].Patterns.Count > 0 ? filters[0].Patterns[0].TrimStart('*', '.') : null,
            ShowOverwritePrompt = true,
        });
        return file?.TryGetLocalPath();
    }

    private enum FileCount
    {
        One,
        Several,
    }
}