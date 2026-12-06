using System.Windows.Input;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using QMM.App.Settings.Abstractions;

namespace QMM.App.Shell.ViewModels;

/// <summary>
/// The banner shown while a required setting is invalid: "Setup incomplete: &lt;list&gt;. [Open settings]". The
/// setup status monitor (F07) fills it. Register it as a singleton (shared state).
/// </summary>
public sealed class SetupBannerViewModel : ObservableObject
{
    public SetupBannerViewModel(ISettingsWindowOpener settingsWindow)
    {
        ArgumentNullException.ThrowIfNull(settingsWindow);
        OpenSettingsCommand = new AsyncRelayCommand(settingsWindow.OpenAsync);
    }

    /// <summary>
    /// The names of the invalid settings, in the order shown. Empty hides the banner.
    /// </summary>
    public IReadOnlyList<string> InvalidSettings
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsVisible));
                OnPropertyChanged(nameof(Text));
            }
        }
    } = [];

    /// <summary>
    /// Whether the banner is shown.
    /// </summary>
    public bool IsVisible => InvalidSettings.Count > 0;

    /// <summary>
    /// The banner's text, without the button.
    /// </summary>
    public string Text => IsVisible ? $"Setup incomplete: {string.Join(", ", InvalidSettings)}." : string.Empty;

    /// <summary>
    /// The banner's "Open settings" button.
    /// </summary>
    public ICommand OpenSettingsCommand { get; }

    /// <summary>
    /// Shows the banner for <paramref name="invalidSettings" />, or hides it when the list is empty. Call it on the
    /// UI thread.
    /// </summary>
    public void Update(IReadOnlyList<string> invalidSettings)
    {
        ArgumentNullException.ThrowIfNull(invalidSettings);
        InvalidSettings = [.. invalidSettings];
    }
}