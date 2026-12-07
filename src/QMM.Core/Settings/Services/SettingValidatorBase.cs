using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Shared result helpers for the validators: every reason starts with the setting's display name from the
/// <see cref="ISettingsCatalog" />.
/// </summary>
public abstract class SettingValidatorBase : ISettingValidator
{
    private readonly ISettingsCatalog _catalog;

    protected SettingValidatorBase(ISettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        _catalog = catalog;
    }

    /// <inheritdoc />
    public abstract SettingKey Key { get; }

    /// <summary>
    /// The setting's name as the user sees it.
    /// </summary>
    protected string DisplayName => _catalog.Get(Key).DisplayName;

    /// <inheritdoc />
    public abstract SettingValidationResult Validate(QmmSettings settings);

    /// <summary>
    /// A valid result.
    /// </summary>
    protected SettingValidationResult Valid() => new(Key, true, null, null);

    /// <summary>
    /// An invalid result whose reason is "<see cref="DisplayName" />: <paramref name="problem" />".
    /// </summary>
    protected SettingValidationResult Invalid(string problem, string? creatableFolder = null) =>
        new(Key, false, $"{DisplayName}: {problem}", creatableFolder);
}