using Avalonia.Input.Platform;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IClipboardService" /> over the owner window's clipboard.
/// </summary>
public sealed class AvaloniaClipboardService(IWindowOwnerProvider owners) : IClipboardService
{
    /// <inheritdoc />
    public async Task<bool> SetTextAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (owners.GetOwner()?.Clipboard is not { } clipboard)
        {
            return false;
        }

        await clipboard.SetTextAsync(text);
        return true;
    }
}