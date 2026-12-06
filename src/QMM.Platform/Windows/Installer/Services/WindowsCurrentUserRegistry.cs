using System.Runtime.Versioning;

using Microsoft.Win32;

using QMM.Core.Installer.Abstractions;

namespace QMM.Platform.Windows.Installer.Services;

/// <summary>
/// <see cref="ICurrentUserRegistry" /> over <see cref="Registry.CurrentUser" />.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCurrentUserRegistry : ICurrentUserRegistry
{
    /// <inheritdoc />
    public string? GetString(string subKey, string valueName)
    {
        using var key = Registry.CurrentUser.OpenSubKey(subKey);
        return key?.GetValue(valueName) as string;
    }

    /// <inheritdoc />
    public void SetString(string subKey, string valueName, string value)
    {
        using var key = Registry.CurrentUser.OpenSubKey(subKey, writable: true)
            ?? throw new IOException($@"The registry key HKCU\{subKey} doesn't exist.");
        key.SetValue(valueName, value, RegistryValueKind.String);
    }
}