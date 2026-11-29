using Microsoft.Extensions.Options;

using QMM.App.Dialogs.Abstractions;
using QMM.App.Settings.Abstractions;
using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;

namespace QMM.App.Settings.Services;

/// <summary>
/// The services every settings form (the Settings window and the first-run wizard) uses, passed as one parameter.
/// Holds no state of its own.
/// </summary>
public sealed class SettingsFormServices(
    IOptionsMonitor<QmmSettings> settings,
    ISettingsValidationService validation,
    ISettingsStore store,
    IMissingFolderCreator folderCreator,
    IModsFolderResolver modsFolderResolver,
    ISettingEditorFactory editors,
    IDialogService dialogs)
{
    /// <summary>
    /// The effective settings the form starts from.
    /// </summary>
    public IOptionsMonitor<QmmSettings> Settings { get; } = settings;

    /// <summary>
    /// Validates the draft.
    /// </summary>
    public ISettingsValidationService Validation { get; } = validation;

    /// <summary>
    /// Saves the changes to <c>settings.json</c>.
    /// </summary>
    public ISettingsStore Store { get; } = store;

    /// <summary>
    /// Creates a missing folder the validator offers to create.
    /// </summary>
    public IMissingFolderCreator FolderCreator { get; } = folderCreator;

    /// <summary>
    /// Derives the mods folder from the game folder, for the empty box's hint.
    /// </summary>
    public IModsFolderResolver ModsFolderResolver { get; } = modsFolderResolver;

    /// <summary>
    /// Creates the editors.
    /// </summary>
    public ISettingEditorFactory Editors { get; } = editors;

    /// <summary>
    /// Shows errors.
    /// </summary>
    public IDialogService Dialogs { get; } = dialogs;
}