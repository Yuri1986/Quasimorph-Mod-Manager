using System.Text;
using System.Text.Json;

using QMM.Core.Library.Models;
using QMM.Core.Settings.Services;

namespace QMM.Tests.Unit.Settings.WhenReadingLenientEnum;

/// <summary>
/// CL-A8: an unknown value is skipped with <c>TrySkip</c>, which, unlike <c>Skip</c>, doesn't throw on a reader that
/// isn't on the final block.
/// </summary>
public class ForANonFinalBlock
{
    [Test]
    [Arguments("""{ "name": "Size", "more": [1, 2] }""", JsonTokenType.EndObject)]
    [Arguments("""["Up", "Down"]""", JsonTokenType.EndArray)]
    [Arguments("7", JsonTokenType.Number)]
    public async Task AnUnknownValue_IsSkippedToItsEnd_AndReadsAsNull(string json, JsonTokenType endToken)
    {
        var (value, token, depth) = ReadWholeValue(json);

        await Assert.That(value).IsNull();
        await Assert.That(token).IsEqualTo(endToken);
        await Assert.That(depth).IsEqualTo(0);
    }

    private static (SortDirection? Value, JsonTokenType Token, int Depth) ReadWholeValue(string json)
    {
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json + " "), isFinalBlock: false, state: default);
        _ = reader.Read();
        var value = new LenientEnumJsonConverter<SortDirection>().Read(ref reader, typeof(SortDirection?), JsonSerializerOptions.Default);
        return (value, reader.TokenType, reader.CurrentDepth);
    }
}