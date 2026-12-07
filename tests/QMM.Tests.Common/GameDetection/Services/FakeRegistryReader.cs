using QMM.Core.GameDetection.Abstractions;

namespace QMM.Tests.Common.GameDetection.Services;

/// <summary>
/// <see cref="IRegistryReader" /> with values set by the test. It can be told to throw, to simulate a registry
/// that can't be read.
/// </summary>
public sealed class FakeRegistryReader : IRegistryReader
{
    private readonly Dictionary<(string SubKey, string ValueName), string> _values = [];

    /// <summary>
    /// When set, every read throws it.
    /// </summary>
    public Exception? Fault { get; set; }

    /// <summary>
    /// When set, runs before every read (to block it, for example).
    /// </summary>
    public Action? BeforeRead { get; set; }

    /// <summary>
    /// Sets the string value <paramref name="valueName" /> of <c>HKLM\<paramref name="subKey" /></c>.
    /// </summary>
    public FakeRegistryReader WithValue(string subKey, string valueName, string value)
    {
        _values[(subKey, valueName)] = value;
        return this;
    }

    /// <inheritdoc />
    public string? GetLocalMachineString(string subKey, string valueName)
    {
        BeforeRead?.Invoke();
        return Fault is { } fault ? throw fault : _values.GetValueOrDefault((subKey, valueName));
    }
}