using System.Text.Json.Nodes;

namespace QMM.Core.Storage.Abstractions;

/// <summary>
/// Upgrades the content of a JSON file of type <typeparamref name="T" /> by one <c>schemaVersion</c>. Register one
/// per step; the store runs them in order. The current version is 1 + the number of registered steps.
/// </summary>
/// <typeparam name="T">The file's content type.</typeparam>
public interface IJsonFileMigration<T>
    where T : class
{
    /// <summary>
    /// The version this step reads. It produces <c>FromVersion + 1</c>.
    /// </summary>
    int FromVersion { get; }

    /// <summary>
    /// Returns the content in the next version's shape. <paramref name="content" /> holds the file's properties
    /// without <c>schemaVersion</c>, and may be changed and returned.
    /// </summary>
    JsonObject Migrate(JsonObject content);
}