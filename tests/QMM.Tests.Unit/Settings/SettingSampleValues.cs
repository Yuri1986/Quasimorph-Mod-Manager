using System.Reflection;

using QMM.Core.Settings.Models;

namespace QMM.Tests.Unit.Settings;

/// <summary>
/// Values that differ from the default for every property type <see cref="QmmSettings" /> uses. A new type fails
/// here, so the class is extended with it.
/// </summary>
public sealed class SettingSampleValues
{
    private readonly bool _flag = true;
    private readonly int _number = 42;
    private readonly long _largeNumber = 4_200_000_000L;

    /// <summary>
    /// A value for <paramref name="property" /> that differs from its type's default.
    /// </summary>
    public object For(PropertyInfo property)
    {
        var type = property.PropertyType;
        return type == typeof(string)
            ? $"value of {property.Name}"
            : type == typeof(IReadOnlyList<string>)
            ? new[] { $"first of {property.Name}", $"second of {property.Name}" }
            : type == typeof(bool)
            ? _flag
            : type == typeof(int)
            ? _number
            : type == typeof(long)
            ? _largeNumber
            : type.IsEnum
            ? Enum.GetValues(type).GetValue(Enum.GetValues(type).Length - 1)!
            : throw new NotSupportedException($"No sample value for {property.Name} ({type.Name}).");
    }
}