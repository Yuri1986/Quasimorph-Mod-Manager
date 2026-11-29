using QMM.Core.AppData.Abstractions;

namespace QMM.Tests.Common.AppData.Services;

/// <summary>
/// <see cref="IAppDataLocation" /> with a root chosen by the test.
/// </summary>
public sealed class FixedAppDataLocation(string root) : IAppDataLocation
{
    /// <inheritdoc />
    public string GetDefaultRoot() => root;
}