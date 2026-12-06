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
public sealed class SettingsFormServices
{
    public SettingsFormServices(
        IOptionsMonitor<QmmSettings> settings,
        ISettingsValidationService validation,
        ISettingsStore store,
        IMissingFolderCreator folderCreator,
        IModsFolderResolver modsFolderResolver,
        ISettingEditorFactory editors,
        IDialogService dialogs)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(validation);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(folderCreator);
        ArgumentNullException.ThrowIfNull(modsFolderResolver);
        ArgumentNullException.ThrowIfNull(editors);
        ArgumentNullException.ThrowIfNull(dialogs);
        Settings = settings;
        Validation = validation;
        Store = store;
        FolderCreator = folderCreator;
        ModsFolderResolver = modsFolderResolver;
        Editors = editors;
        Dialogs = dialogs;
    }

    /// <summary>
    /// The effective settings the form starts from.
    /// </summary>
    public IOptionsMonitor<QmmSettings> Settings { get; }

    /// <summary>
    /// Validates the draft.
    /// </summary>
    public ISettingsValidationService Validation { get; }

    /// <summary>
    /// Saves the changes to <c>settings.json</c>.
    /// </summary>
    public ISettingsStore Store { get; }

    /// <summary>
    /// Creates a missing folder the validator offers to create.
    /// </summary>
    public IMissingFolderCreator FolderCreator { get; }

    /// <summary>
    /// Derives the mods folder from the game folder, for the empty box's hint.
    /// </summary>
    public IModsFolderResolver ModsFolderResolver { get; }

    /// <summary>
    /// Creates the editors.
    /// </summary>
    public ISettingEditorFactory Editors { get; }

    /// <summary>
    /// Shows errors.
    /// </summary>
    public IDialogService Dialogs { get; }
}