namespace QMM.Core.Settings.Abstractions;

/// <summary>
/// The environment and command-line overrides that were left out of the settings configuration because their value
/// doesn't convert to the setting's type, so the UI and the log can say so, as they do for an unusable
/// <c>settings.json</c>.
/// </summary>
public interface IRejectedSettingOverrides
{
    /// <summary>
    /// One message per rejected override, empty when none was rejected or the configuration isn't built yet.
    /// </summary>
    IReadOnlyList<string> Problems { get; }

    /// <summary>
    /// Replaces <see cref="Problems" />. The configuration factory calls it each time it builds the configuration.
    /// </summary>
    void Report(IReadOnlyList<string> problems);
}