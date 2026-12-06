using Avalonia.Input.Platform;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Shell.Abstractions;

namespace QMM.App.Shell.Services;

/// <summary>
/// <see cref="IClipboardService" /> over the owner window's clipboard.
/// </summary>
public sealed class AvaloniaClipboardService : IClipboardService
{
    private readonly IWindowOwnerProvider _owners;

    public AvaloniaClipboardService(IWindowOwnerProvider owners)
    {
        ArgumentNullException.ThrowIfNull(owners);
        _owners = owners;
    }

    /// <inheritdoc />
    public async Task<bool> SetTextAsync(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (_owners.GetOwner()?.Clipboard is not { } clipboard)
        {
            return false;
        }

        await clipboard.SetTextAsync(text);
        return true;
    }
}