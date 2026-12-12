using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Core.Settings.Services;

/// <summary>
/// Reads a nullable enum written by name, giving <see langword="null" /> for anything that isn't the name of one of its
/// values (an unknown name, a number, a list of names, an object), so an odd value of a preference never makes the
/// whole file unreadable. Writes the value's name. An unknown value isn't kept: it reads as <see langword="null" />, so
/// the next save drops it (or writes <see langword="null" />, if the property doesn't leave out null values).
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

        SkipValue(ref reader);
        return null;
    }

    // TrySkip, unlike Skip, also works when the reader isn't on the final block. If it lacks the rest of the value it
    // leaves the reader where it was, so the value is then read to its end token by hand.
    private static void SkipValue(ref Utf8JsonReader reader)
    {
        if (reader.TrySkip() || reader.TokenType is not (JsonTokenType.StartObject or JsonTokenType.StartArray))
        {
            return;
        }

        var depth = reader.CurrentDepth;
        while (reader.Read() && reader.CurrentDepth > depth)
        {
        }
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