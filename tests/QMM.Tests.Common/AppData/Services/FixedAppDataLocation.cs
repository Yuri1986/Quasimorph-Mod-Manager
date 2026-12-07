using QMM.Core.AppData.Abstractions;

namespace QMM.Tests.Common.AppData.Services;

/// <summary>
/// <see cref="IAppDataLocation" /> with a root chosen by the test.
/// </summary>
public sealed class FixedAppDataLocation : IAppDataLocation
{
    private readonly string _root;

    public FixedAppDataLocation(string root)
    {
        _root = root;
    }

    /// <inheritdoc />
    public string GetDefaultRoot() => _root;

    /// <inheritdoc />
    public StringComparison PathComparison { get; init; } = StringComparison.Ordinal;
}