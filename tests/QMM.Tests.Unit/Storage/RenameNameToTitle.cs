using System.Text.Json.Nodes;

using QMM.Core.Storage.Abstractions;

namespace QMM.Tests.Unit.Storage;

/// <summary>
/// Migration from version 1 to 2 of <see cref="RenamedDocument" />: renames <c>name</c> to <c>title</c>.
/// </summary>
public sealed class RenameNameToTitle : IJsonFileMigration<RenamedDocument>
{
    public int FromVersion => 1;

    public JsonObject Migrate(JsonObject content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var name = content["name"];
        content.Remove("name");
        content["title"] = name;
        return content;
    }
}