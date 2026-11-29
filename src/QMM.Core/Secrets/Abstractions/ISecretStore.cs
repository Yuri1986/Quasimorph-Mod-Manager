namespace QMM.Core.Secrets.Abstractions;

/// <summary>
/// Keeps small secrets (the GitHub token) under OS protection in <c>&lt;AppData&gt;</c>: DPAPI on Windows, a file
/// only the user can read (<c>0600</c>) on Linux. Values are never logged.
/// </summary>
public interface ISecretStore
{
    /// <summary>
    /// Reads the secret <paramref name="name" />.
    /// </summary>
    /// <returns>The value, or <see langword="null" /> when none is stored or it can't be read (the reason is
    /// logged).</returns>
    string? Get(string name);

    /// <summary>
    /// Stores <paramref name="value" /> as <paramref name="name" />, replacing any earlier value.
    /// </summary>
    /// <exception cref="IOException">The value couldn't be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The value couldn't be written.</exception>
    void Set(string name, string value);

    /// <summary>
    /// Deletes the secret <paramref name="name" />, if it exists.
    /// </summary>
    /// <exception cref="IOException">The value couldn't be deleted.</exception>
    /// <exception cref="UnauthorizedAccessException">The value couldn't be deleted.</exception>
    void Delete(string name);
}
