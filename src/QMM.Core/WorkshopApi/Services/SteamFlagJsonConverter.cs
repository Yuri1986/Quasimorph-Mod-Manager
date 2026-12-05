using System.Text.Json;
using System.Text.Json.Serialization;

namespace QMM.Core.WorkshopApi.Services;

/// <summary>
/// Reads a Steam flag that the Web API sends as <c>0</c>/<c>1</c>, but which might also arrive as a JSON boolean or a
/// quoted number. Anything else counts as <see langword="false" />, so an odd value never fails the whole answer.
/// </summary>
public sealed class SteamFlagJsonConverter : JsonConverter<bool>
{
    /// <inheritdoc />
    public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.TokenType switch
        {
            JsonTokenType.True => true,
            JsonTokenType.Number => reader.TryGetInt64(out var number) && number != 0,
            JsonTokenType.String => reader.GetString() is { } text
                && (text == "1" || string.Equals(text, "true", StringComparison.OrdinalIgnoreCase)),
            _ => false,
        };

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteNumberValue(value ? 1 : 0);
    }
}