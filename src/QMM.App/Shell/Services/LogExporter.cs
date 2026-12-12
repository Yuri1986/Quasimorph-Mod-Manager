using System.Globalization;
using System.IO.Abstractions;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Dialogs.Models;
using QMM.App.Shell.Abstractions;
using QMM.Core.Time.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="ILogExporter" /> over the clipboard, the save-file picker and the file system. Holds no state.
/// </summary>
public sealed class LogExporter : ILogExporter
{
    private static readonly FilePickerFilter[] ExportFilters =
    [
        new("Text file", ["*.txt"]),
        new("All files", ["*"]),
    ];

    private readonly IClipboardService _clipboard;
    private readonly IFilePickerService _picker;
    private readonly IFileSystem _fileSystem;
    private readonly IDialogService _dialogs;
    private readonly IClock _clock;
    private readonly ILogger<LogExporter> _logger;

    public LogExporter(
        IClipboardService clipboard,
        IFilePickerService picker,
        IFileSystem fileSystem,
        IDialogService dialogs,
        IClock clock,
        ILogger<LogExporter> logger)
    {
        ArgumentNullException.ThrowIfNull(clipboard);
        ArgumentNullException.ThrowIfNull(picker);
        ArgumentNullException.ThrowIfNull(fileSystem);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(logger);
        _clipboard = clipboard;
        _picker = picker;
        _fileSystem = fileSystem;
        _dialogs = dialogs;
        _clock = clock;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task CopyAsync(string text)
    {
        if (!await _clipboard.SetTextAsync(text))
        {
            await _dialogs.ShowErrorAsync("Can't copy the log", "No clipboard is available.");
        }
    }

    /// <inheritdoc />
    public async Task ExportAsync(Func<string> text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (await _picker.SaveFileAsync("Export log", ExportFileName(), ExportFilters) is not { } path)
        {
            return;
        }

        try
        {
            await _fileSystem.File.WriteAllTextAsync(path, text() + Environment.NewLine);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't export the log to {Path}", path);
            await _dialogs.ShowErrorAsync("Can't export the log", exception.Message);
        }
    }

    private string ExportFileName() =>
        string.Create(CultureInfo.InvariantCulture, $"qmm-log-{_clock.UtcNow.ToLocalTime():yyyy-MM-dd}.txt");
}