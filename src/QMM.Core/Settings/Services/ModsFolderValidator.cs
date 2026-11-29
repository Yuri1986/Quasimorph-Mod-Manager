using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Mods folder (set, or derived from the game folder): exists and is writable. A missing folder whose parent exists
/// is reported as creatable.
/// </summary>
public sealed class ModsFolderValidator : FolderSettingValidatorBase
{
    private readonly IModsFolderResolver _resolver;
    private readonly IWriteAccessProbe _probe;

    public ModsFolderValidator(IFileSystem fileSystem, IModsFolderResolver resolver, IWriteAccessProbe probe)
        : base(fileSystem)
    {
        ArgumentNullException.ThrowIfNull(resolver);
        ArgumentNullException.ThrowIfNull(probe);
        _resolver = resolver;
        _probe = probe;
    }

    /// <inheritdoc />
    public override SettingKey Key => SettingKey.ModsFolder;

    /// <inheritdoc />
    protected override string DisplayName => "Mods folder";

    /// <inheritdoc />
    public override SettingValidationResult Validate(QmmSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        var folder = _resolver.Resolve(settings);
        if (folder is null)
        {
            return Invalid("not set (set the game folder first)");
        }

        if (CheckPath(folder) is { } failure)
        {
            return failure;
        }

        if (!FileSystem.Directory.Exists(folder))
        {
            var parent = FileSystem.Path.GetDirectoryName(folder);
            var creatable = parent is not null && FileSystem.Directory.Exists(parent) ? folder : null;
            return Invalid($"{folder} doesn't exist", creatable);
        }

        return _probe.CanWrite(folder) ? Valid() : Invalid($"{folder} isn't writable");
    }
}