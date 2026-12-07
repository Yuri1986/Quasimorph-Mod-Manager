using Microsoft.Extensions.Options;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="ISettingsValidationService" /> over the registered <see cref="ISettingValidator" />s.
/// </summary>
public sealed class SettingsValidationService : ISettingsValidationService
{
    private readonly Dictionary<SettingKey, ISettingValidator> _validators;
    private readonly IOptionsMonitor<QmmSettings> _settings;
    private readonly ISettingsCatalog _catalog;

    /// <exception cref="ArgumentException">A setting has no validator, or more than one.</exception>
    public SettingsValidationService(
        IEnumerable<ISettingValidator> validators,
        IOptionsMonitor<QmmSettings> settings,
        ISettingsCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(validators);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(catalog);

        _settings = settings;
        _catalog = catalog;
        _validators = [];
        foreach (var validator in validators)
        {
            if (!_validators.TryAdd(validator.Key, validator))
            {
                throw new ArgumentException($"{validator.Key} has more than one validator.", nameof(validators));
            }
        }

        var missing = Enum.GetValues<SettingKey>().Where(key => !_validators.ContainsKey(key)).ToList();
        if (missing.Count > 0)
        {
            throw new ArgumentException($"No validator for {string.Join(", ", missing)}.", nameof(validators));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<SettingValidationResult> Validate(params SettingKey[] keys) =>
        Validate(_settings.CurrentValue, keys);

    /// <inheritdoc />
    public IReadOnlyList<SettingValidationResult> Validate(QmmSettings settings, params SettingKey[] keys)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(keys);

        var selected = keys.Length == 0 ? Enum.GetValues<SettingKey>() : keys.Distinct();
        return [.. selected.Select(key => _validators[key].Validate(settings))];
    }

    /// <inheritdoc />
    public string GetDisplayName(SettingKey key) => _catalog.Get(key).DisplayName;
}