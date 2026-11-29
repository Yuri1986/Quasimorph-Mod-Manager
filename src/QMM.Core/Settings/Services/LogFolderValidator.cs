using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Log folder: exists and is writable, or can be created (its nearest existing parent is writable).
/// </summary>
public sealed class LogFolderValidator : FolderSettingValidatorBase
{
    private readonly IWriteAccessProbe _probe;

    public LogFolderValidator(IFileSystem fileSystem, IWriteAccessProbe probe)
        : base(fileSystem)
    {
        ArgumentNullException.ThrowIfNull(probe);
        _probe = probe;
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.LogFolder;

    /// <inheritdoc />
    protected override string DisplayName => "Log folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = settings.LogFolder;
        if (CheckPath(folder) is { } failure)
        {
            return failure;
        }

        if (FileSystem.Directory.Exists(folder))
        {
            return _probe.CanWrite(folder!) ? Valid() : Invalid($"{folder} isn't writable");
        }

        var ancestor = FileSystem.Path.GetDirectoryName(folder);
        while (ancestor is not null && !FileSystem.Directory.Exists(ancestor))
        {
            ancestor = FileSystem.Path.GetDirectoryName(ancestor);
        }

        return ancestor is not null && _probe.CanWrite(ancestor)
            ? Valid()
            : Invalid($"{folder} doesn't exist and can't be created");
    }
}