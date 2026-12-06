namespace QMM.Core.Installer.Abstractions;

/// <summary>
/// Reads and writes string values under the Windows registry's <c>HKEY_CURRENT_USER</c>. Implemented in
/// QMM.Platform/Windows.
/// </summary>
public interface ICurrentUserRegistry
{
    /// <summary>
    /// Returns the string value <paramref name="valueName" /> of <c>HKCU\<paramref name="subKey" /></c>, or
    /// <see langword="null" /> when the key or value is missing or isn't a string.
    /// </summary>
    string? GetString(string subKey, string valueName);

    /// <summary>
    /// Sets the string value <paramref name="valueName" /> of the existing key <c>HKCU\<paramref name="subKey" /></c>.
    /// </summary>
    /// <exception cref="IOException">The key doesn't exist or can't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The user may not write the key.</exception>
    void SetString(string subKey, string valueName, string value);
}