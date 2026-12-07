namespace QMM.Core.Import.Abstractions;

/// <summary>
/// Folders under <c>&lt;AppData&gt;/staging</c> that an import extracts or copies into before installing.
/// </summary>
public interface IStagingArea
{
    /// <summary>
    /// Creates a new, empty <c>&lt;AppData&gt;/staging/&lt;guid&gt;</c> folder and returns its full path.
    /// </summary>
    string CreateFolder();

    /// <summary>
    /// Deletes <paramref name="folder" /> with everything in it, if it exists. A folder outside the staging folder is
    /// refused. A failure is logged, not thrown, so clean-up never hides the import's own result. The delete runs off
    /// the caller's thread.
    /// </summary>
    Task DeleteFolderAsync(string folder);
}