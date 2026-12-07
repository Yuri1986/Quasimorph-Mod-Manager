using System.Text;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.ModLists.Abstractions;
using QMM.App.ModLists.ViewModels;
using QMM.Core.ModLists.Abstractions;
using QMM.Core.ModLists.Exceptions;
using QMM.Core.ModLists.Models;

namespace QMM.App.ModLists.Services;

/// <summary>
/// <see cref="IModListFileTransfer" /> over <see cref="IFilePickerService" /> and <see cref="IModListFiles" />. Holds
/// no state.
/// </summary>
public sealed class ModListFileTransfer : IModListFileTransfer
{
    private static readonly FilePickerFilter ListFilter = new("QMM mod list", ["*.json"]);

    private readonly IModListFiles _files;
    private readonly IFilePickerService _picker;
    private readonly IDialogService _dialogs;
    private readonly ILogger<ModListFileTransfer> _logger;

    public ModListFileTransfer(
        IModListFiles files,
        IFilePickerService picker,
        IDialogService dialogs,
        ILogger<ModListFileTransfer> logger)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _files = files;
        _picker = picker;
        _dialogs = dialogs;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ModList?> ImportAsync()
    {
        if (await _picker.PickFileAsync("Import mod list", [ListFilter]) is not { } path)
        {
            return null;
        }

        try
        {
            return await _files.ImportAsync(path);
        }
        catch (ModListFileException exception)
        {
            _logger.LogWarning(exception, "Couldn't import the mod list {Path}", path);
            await _dialogs.ShowErrorAsync("Can't import the mod list", exception.Message);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task ExportAsync(string name, Func<ModList> compose)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(compose);
        var path = await _picker.SaveFileAsync(
            "Export mod list",
            FileNameFor(name) + ".json",
            [ListFilter, new FilePickerFilter("All files", ["*"])]);
        if (path is null)
        {
            return;
        }

        try
        {
            await _files.ExportAsync(path, compose());
            if (_logger.IsEnabled(LogLevel.Information))
            {
                _logger.LogInformation("Exported the mod list {ModList} to {Path}", name, path);
            }
        }
        catch (ModListFileException exception)
        {
            _logger.LogError(exception, "Couldn't export the mod list to {Path}", path);
            await _dialogs.ShowErrorAsync("Can't export the mod list", exception.Message);
        }
    }

    // The same characters are replaced on every OS, so a name gives the same file name everywhere. Not
    // IFolderNameSanitizer: the spec names the file with "_" for each such character, not a space.
    private static string FileNameFor(string name)
    {
        var builder = new StringBuilder(name.Length);
        foreach (var character in name.Trim())
        {
            builder.Append(char.IsControl(character) || "<>:\"/\\|?*".Contains(character, StringComparison.Ordinal) ? '_' : character);
        }

        return builder.Length == 0 ? ModListMenuViewModel.DefaultName : builder.ToString();
    }
}