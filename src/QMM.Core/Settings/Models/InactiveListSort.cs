using System.Text.Json.Serialization;

using QMM.Core.Library.Models;
using QMM.Core.Settings.Services;

namespace QMM.Core.Settings.Models;

/// <summary>
/// How the user last sorted the Inactive list, kept as <c>inactiveSort</c> in <c>settings.json</c> (issue #177). Not a
/// setting: it isn't in the Settings window or <c>QmmSettings</c>. A missing or unknown value of either part reads as
/// <see langword="null" />, and that part uses the default (<see cref="ModSortOrder.Default" />); it never makes
/// <c>settings.json</c> count as corrupt.
/// </summary>
public sealed record InactiveListSort
{
    /// <summary>
    /// What the list is sorted by.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(LenientEnumJsonConverter<ModSortKey>))]
    public ModSortKey? Key { get; init; }

    /// <summary>
    /// Which way.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(LenientEnumJsonConverter<SortDirection>))]
    public SortDirection? Direction { get; init; }
}