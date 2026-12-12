using QMM.App.Settings.ViewModels;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Abstractions;

/// <summary>
/// "Create folder" in a settings form: creates the folder a folder box offers to create.
/// </summary>
public interface IFormFolderCreator
{
    /// <summary>
    /// Creates the folder of <paramref name="folder" />'s setting in <paramref name="draft" />, and tells the user when
    /// it can't. Never throws an unexpected failure: it is logged.
    /// </summary>
    /// <exception cref="OperationCanceledException">Something it waited on (the error dialog) was cancelled; passed on,
    /// not logged.</exception>
    Task CreateAsync(QmmSettings draft, FolderSettingViewModel folder);
}