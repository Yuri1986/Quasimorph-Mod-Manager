using QMM.Core.Storage.Exceptions;

namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Loads and saves one of QMM's own JSON files (settings, state, queue). Each file is a JSON object whose first
/// property is <c>schemaVersion</c>, followed by the properties of <typeparamref name="T" />. Saving is atomic: a
/// crash during a save leaves the previous file intact.
/// </summary>
/// <typeparam name="T">The file's content.</typeparam>
public interface IJsonFileStore<T>
    where T : class
{
    /// <summary>
    /// The <c>schemaVersion</c> this build writes.
    /// </summary>
    int CurrentVersion { get; }

    /// <summary>
    /// Loads <paramref name="path" />, migrating it in memory when it has an older <c>schemaVersion</c>.
    /// </summary>
    /// <returns>The content, or <see langword="null" /> when the file doesn't exist.</returns>
    /// <exception cref="JsonFileCorruptException">
    /// The file isn't valid; it has been moved aside to <see cref="JsonFileCorruptException.BackupPath" />.
    /// </exception>
    /// <exception cref="JsonFileVersionTooNewException">
    /// The file was written by a newer QMM; it is left untouched.
    /// </exception>
    Task<T?> LoadAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves <paramref name="value" /> to <paramref name="path" /> atomically, creating the folder if needed. An
    /// existing file that isn't valid JSON is moved aside first, never overwritten.
    /// </summary>
    /// <exception cref="JsonFileVersionTooNewException">
    /// The existing file was written by a newer QMM; it is left untouched.
    /// </exception>
    Task SaveAsync(string path, T value, CancellationToken cancellationToken = default);
}