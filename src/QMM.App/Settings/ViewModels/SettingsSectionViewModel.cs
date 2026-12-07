using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.Models;

namespace QMM.App.Settings.ViewModels;

/// <summary>
/// One section of the Settings window: its entry in the navigation (with a dot while one of its values is invalid)
/// and the editors it shows.
/// </summary>
public sealed partial class SettingsSectionViewModel : ObservableObject
{
    public SettingsSectionViewModel(
        SettingsSectionId id,
        string label,
        string title,
        string description,
        IReadOnlyList<SettingEditorViewModel> editors,
        IReadOnlyList<SettingEditorViewModel> trailingEditors,
        Action<SettingsSectionViewModel> pick)
    {
        ArgumentNullException.ThrowIfNull(editors);
        ArgumentNullException.ThrowIfNull(trailingEditors);
        ArgumentNullException.ThrowIfNull(pick);
        Id = id;
        Label = label;
        Title = title;
        Description = description;
        Editors = editors;
        TrailingEditors = trailingEditors;
        PickCommand = new RelayCommand(() => pick(this));
    }

    /// <summary>
    /// The section's ID.
    /// </summary>
    public SettingsSectionId Id { get; }

    /// <summary>
    /// The navigation entry's text.
    /// </summary>
    public string Label { get; }

    /// <summary>
    /// The heading above the section's settings.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// One line under the heading.
    /// </summary>
    public string Description { get; }

    /// <summary>
    /// The settings the section shows, in order.
    /// </summary>
    public IReadOnlyList<SettingEditorViewModel> Editors { get; }

    /// <summary>
    /// The settings shown after the section's own panel (the Downloads section shows "Download SteamCMD" between).
    /// </summary>
    public IReadOnlyList<SettingEditorViewModel> TrailingEditors { get; }

    /// <summary>
    /// The navigation entry's AutomationId.
    /// </summary>
    public string AutomationId => $"Settings.Section.{Id}";

    /// <summary>
    /// Whether the section is shown.
    /// </summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    /// <summary>
    /// Whether one of the section's values is invalid (the navigation shows a dot).
    /// </summary>
    [ObservableProperty]
    public partial bool HasIssue { get; private set; }

    /// <summary>
    /// Shows this section.
    /// </summary>
    public IRelayCommand PickCommand { get; }

    /// <summary>
    /// Updates <see cref="HasIssue" /> from the editors.
    /// </summary>
    public void Refresh() => HasIssue = Editors.Concat(TrailingEditors).Any(editor => !editor.IsValid);
}