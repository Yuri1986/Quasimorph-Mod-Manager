using System.IO.Abstractions;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="IMissingFolderCreator" /> on <see cref="IFileSystem" />.
/// </summary>
public sealed class MissingFolderCreator : IMissingFolderCreator
{
    private readonly ISettingsValidationService _validation;
    private readonly IFileSystem _fileSystem;

    public MissingFolderCreator(ISettingsValidationService validation, IFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(fileSystem);
        _validation = validation;
        _fileSystem = fileSystem;
    }

    /// <inheritdoc />
    public SettingValidationResult CreateFolder(SettingKey key) => Create(() => _validation.Validate(key)[0]);

    /// <inheritdoc />
    public SettingValidationResult CreateFolder(QmmSettings settings, SettingKey key)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return Create(() => _validation.Validate(settings, key)[0]);
    }

    private SettingValidationResult Create(Func<SettingValidationResult> validate)
    {
        var result = validate();
        if (result.CreatableFolder is not { } folder)
        {
            return result;
        }

        try
        {
            _fileSystem.Directory.CreateDirectory(folder);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return result with
            {
                Reason = $"{result.Reason}, and it couldn't be created: {exception.Message}",
                CreatableFolder = null,
            };
        }

        return validate();
    }
}