using QMM.Core.Settings.Abstractions;

namespace QMM.Core.Settings.Services;

/// <summary>
/// <see cref="IRejectedSettingOverrides" /> in one field. Singleton: the configuration factory writes it, the startup
/// log and the status bar read it. It needs nothing, so it can be taken while the configuration is built (before
/// logging exists).
/// </summary>
public sealed class RejectedSettingOverrides : IRejectedSettingOverrides
{
    private IReadOnlyList<string> _problems = [];

    /// <inheritdoc />
    public IReadOnlyList<string> Problems => Volatile.Read(ref _problems);

    /// <inheritdoc />
    public void Report(IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(problems);
        Volatile.Write(ref _problems, [.. problems]);
    }
}