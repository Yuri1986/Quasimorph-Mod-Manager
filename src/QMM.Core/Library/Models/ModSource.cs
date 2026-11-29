using System.Text.Json.Serialization;

namespace QMM.Core.Library.Models;

/// <summary>
/// Where an installed mod came from (spec: "Mod sources and identity"). Stored in <c>state.json</c> as an object
/// whose <c>kind</c> is <c>workshop</c>, <c>github</c>, <c>archive</c> or <c>manual</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(WorkshopModSource), "workshop")]
[JsonDerivedType(typeof(GitHubModSource), "github")]
[JsonDerivedType(typeof(ArchiveModSource), "archive")]
[JsonDerivedType(typeof(ManualModSource), "manual")]
public abstract record ModSource;