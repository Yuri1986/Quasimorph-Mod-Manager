using System.Runtime.Versioning;

using Microsoft.Win32;

using QMM.Core.GameDetection.Abstractions;

namespace QMM.Platform.Windows.GameDetection.Services;

/// <summary>
/// <see cref="IRegistryReader" /> over <see cref="Registry" />. Reads the 64-bit view, where the given sub key is
/// taken literally (a <c>WOW6432Node</c> path reaches the 32-bit entries).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsRegistryReader : IRegistryReader
{
    /// <inheritdoc />
    public string? GetLocalMachineString(string subKey, string valueName)
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.OpenSubKey(subKey);
        return key?.GetValue(valueName) as string;
    }
}