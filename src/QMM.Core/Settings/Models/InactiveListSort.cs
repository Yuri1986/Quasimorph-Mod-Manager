using System.Text.Json.Serialization;

using QMM.Core.Library.Models;

namespace QMM.Core.Settings.Models;

/// <summary>
/// How the user last sorted the Inactive list, kept as <c>inactiveSort</c> in <c>settings.json</c> (issue #177). Not a
/// setting: it isn't in the Settings window or <c>QmmSettings</c>. A missing or unknown value uses the default.
/// </summary>
public sealed record InactiveListSort
{
    /// <summary>
    /// What the list is sorted by.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<ModSortKey>))]
    public ModSortKey? Key { get; init; }

    /// <summary>
    /// Which way.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(JsonStringEnumConverter<SortDirection>))]
    public SortDirection? Direction { get; init; }
}