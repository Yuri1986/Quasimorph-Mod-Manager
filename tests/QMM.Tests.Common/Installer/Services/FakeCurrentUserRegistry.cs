using QMM.Core.Installer.Abstractions;

namespace QMM.Tests.Common.Installer.Services;

/// <summary>
/// <see cref="ICurrentUserRegistry" /> in memory. Keys exist once a value is set with <see cref="With" />; writes to a
/// missing key throw like the real registry, and <see cref="FailWritesWith" /> and <see cref="FailReadsWith" /> make
/// every write or read throw.
/// </summary>
public sealed class FakeCurrentUserRegistry : ICurrentUserRegistry
{
    private readonly Dictionary<string, Dictionary<string, string>> _keys = new(StringComparer.OrdinalIgnoreCase);
    private Exception? _writeFailure;
    private Exception? _readFailure;

    /// <summary>
    /// The number of successful writes.
    /// </summary>
    public int Writes { get; private set; }

    /// <summary>
    /// Creates the key if needed and sets a value in it.
    /// </summary>
    public FakeCurrentUserRegistry With(string subKey, string valueName, string value)
    {
        if (!_keys.TryGetValue(subKey, out var values))
        {
            values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            _keys[subKey] = values;
        }

        values[valueName] = value;
        return this;
    }

    /// <summary>
    /// Makes every later <see cref="SetString" /> throw <paramref name="failure" />.
    /// </summary>
    public FakeCurrentUserRegistry FailWritesWith(Exception failure)
    {
        _writeFailure = failure;
        return this;
    }

    /// <summary>
    /// Makes every later <see cref="GetString" /> throw <paramref name="failure" />.
    /// </summary>
    public FakeCurrentUserRegistry FailReadsWith(Exception failure)
    {
        _readFailure = failure;
        return this;
    }

    /// <inheritdoc />
    public string? GetString(string subKey, string valueName)
    {
        return _readFailure is not null
            ? throw _readFailure
            : _keys.TryGetValue(subKey, out var values) && values.TryGetValue(valueName, out var value) ? value : null;
    }

    /// <inheritdoc />
    public void SetString(string subKey, string valueName, string value)
    {
        if (_writeFailure is not null)
        {
            throw _writeFailure;
        }

        if (!_keys.TryGetValue(subKey, out var values))
        {
            throw new IOException($"The key {subKey} doesn't exist.");
        }

        values[valueName] = value;
        Writes++;
    }
}