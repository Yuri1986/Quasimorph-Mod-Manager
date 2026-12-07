using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.Logging;

using QMM.App.Dialogs.Abstractions;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App.GitHub.ViewModels;

/// <summary>
/// The GitHub token row of the Settings window: "Set" or "Not set", a masked box with "Set token", and "Clear token".
/// Both act at once on the protected storage (not on Save), because the token never passes through
/// <c>settings.json</c>. The token itself is never shown or logged.
/// </summary>
public sealed partial class GitHubTokenViewModel : ObservableObject
{
    /// <summary>
    /// The title of the error shown when the token can't be stored or deleted.
    /// </summary>
    public const string ErrorTitle = "Can't change the GitHub token";

    private readonly IGitHubTokenStore _store;
    private readonly IDialogService _dialogs;
    private readonly ILogger<GitHubTokenViewModel> _logger;

    public GitHubTokenViewModel(IGitHubTokenStore store, IDialogService dialogs, ILogger<GitHubTokenViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        _store = store;
        _dialogs = dialogs;
        _logger = logger;
        IsSet = store.IsSet;
    }

    /// <summary>
    /// Whether a token is stored.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    [NotifyCanExecuteChangedFor(nameof(ClearCommand))]
    public partial bool IsSet { get; private set; }

    /// <summary>
    /// "Set" or "Not set".
    /// </summary>
    public string Status => IsSet ? "Set" : "Not set";

    /// <summary>
    /// The new token typed into the masked box.
    /// </summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SetCommand))]
    public partial string NewToken { get; set; } = string.Empty;

    /// <summary>
    /// Stores <see cref="NewToken" /> and empties the box.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSet))]
    private Task SetAsync() => ChangeAsync(
        () => _store.Set(NewToken),
        () => _logger.LogInformation("The GitHub token was set"));

    /// <summary>
    /// Deletes the stored token.
    /// </summary>
    [RelayCommand(CanExecute = nameof(IsSet))]
    private Task ClearAsync() => ChangeAsync(
        _store.Clear,
        () => _logger.LogInformation("The GitHub token was cleared"));

    private bool CanSet() => !string.IsNullOrWhiteSpace(NewToken);

    // logDone writes the entry for a change that worked: a fixed message per change, so the template stays constant.
    private async Task ChangeAsync(Action change, Action logDone)
    {
        try
        {
            change();
            if (_logger.IsEnabled(LogLevel.Information))
            {
                logDone();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "Couldn't change the GitHub token");
            await _dialogs.ShowErrorAsync(ErrorTitle, exception.Message);
        }
        finally
        {
            NewToken = string.Empty;
            IsSet = _store.IsSet;
        }
    }
}