using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Reads a nullable enum written by name, giving <see langword="null" /> for anything that isn't the name of one of its
/// values (an unknown name, a number, a list of names, an object), so an odd value of a preference never makes the
/// whole file unreadable. Writes the value's name.
/// </summary>
/// <typeparam name="TEnum">The enum.</typeparam>
public sealed class LenientEnumJsonConverter<TEnum> : JsonConverter<TEnum?>
    where TEnum : struct, Enum
{
    /// <inheritdoc />
    public override TEnum? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String
            && reader.GetString() is { } name
            && Enum.GetNames<TEnum>().FirstOrDefault(known => string.Equals(known, name, StringComparison.OrdinalIgnoreCase)) is { } match)
        {
            return Enum.Parse<TEnum>(match);
        }

        reader.Skip();
        return null;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TEnum? value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (value is { } known)
        {
            writer.WriteStringValue(known.ToString());
        }
        else
        {
            writer.WriteNullValue();
        }
    }
}