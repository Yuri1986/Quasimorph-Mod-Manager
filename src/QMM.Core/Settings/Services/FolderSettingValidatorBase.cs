using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Shared checks for settings that hold a folder: set, absolute, existing.
/// </summary>
public abstract class FolderSettingValidatorBase : SettingValidatorBase
{
    protected FolderSettingValidatorBase(IFileSystem fileSystem, ISettingsCatalog catalog)
        : base(catalog)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        FileSystem = fileSystem;
    }

    protected IFileSystem FileSystem { get; }

    /// <summary>
    /// Returns a failure when <paramref name="path" /> is empty or not absolute, otherwise <see langword="null" />.
    /// </summary>
    protected SettingValidationResult? CheckPath(string? path)
    {
        return string.IsNullOrWhiteSpace(path)
            ? Invalid("not set")
            : FileSystem.Path.IsPathFullyQualified(path) ? null : Invalid($"{path} isn't an absolute path");
    }

    /// <summary>
    /// Returns a failure when <paramref name="path" /> is empty, not absolute or not an existing folder, otherwise
    /// <see langword="null" />.
    /// </summary>
    protected SettingValidationResult? CheckExistingFolder(string? path) =>
        CheckPath(path) ?? (FileSystem.Directory.Exists(path) ? null : Invalid($"{path} doesn't exist"));
}