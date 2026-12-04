using CommunityToolkit.Mvvm.Input;

namespace QMM.App.Library.ViewModels;

/// <summary>
/// One mod of the Player.log check dialog that failed to load: its title, the log's reason, a hint, and Show mod.
/// </summary>
public sealed class PlayerLogFailureViewModel
{
    public PlayerLogFailureViewModel(string folder, string title, string reason, string hint, bool isInstalled, Action<string> show)
    {
        ArgumentNullException.ThrowIfNull(show);
        Folder = folder;
        Title = title;
        Reason = reason;
        Hint = hint;
        ShowCommand = new RelayCommand(() => show(Folder), () => isInstalled);
    }

    /// <summary>
    /// The mod's folder, as the log spells it.
    /// </summary>
    public string Folder { get; }

    /// <summary>
    /// The mod's title, or the folder when it is no longer installed.
    /// </summary>
    public string Title { get; }

    /// <summary>
    /// The reason the log gives.
    /// </summary>
    public string Reason { get; }

    /// <summary>
    /// What to check next.
    /// </summary>
    public string Hint { get; }

    /// <summary>
    /// The row's AutomationId.
    /// </summary>
    public string AutomationId => $"PlayerLog.Failure.{Folder}";

    /// <summary>
    /// Closes the dialog and selects the mod in the library; unavailable when it is no longer installed.
    /// </summary>
    public IRelayCommand ShowCommand { get; }
}