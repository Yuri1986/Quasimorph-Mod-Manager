namespace QMM.Core.GameDetection.Abstractions;

/// <summary>
/// Reads string values from the Windows registry (<c>HKEY_LOCAL_MACHINE</c>). Implemented in QMM.Platform/Windows.
/// </summary>
public interface IRegistryReader
{
    /// <summary>
    /// Returns the string value <paramref name="valueName" /> of <c>HKLM\<paramref name="subKey" /></c>, or
    /// <see langword="null" /> when the key or value is missing or isn't a string.
    /// </summary>
    string? GetLocalMachineString(string subKey, string valueName);
}