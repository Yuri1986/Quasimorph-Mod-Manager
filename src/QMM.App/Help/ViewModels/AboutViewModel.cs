using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using QMM.App.Dialogs.ViewModels;
using QMM.Core;
using QMM.Core.Shell.Abstractions;
using QMM.Core.Shell.Exceptions;

namespace QMM.App.Help.ViewModels;

/// <summary>
/// Help → About: the version, the repository link and the license.
/// </summary>
public sealed class AboutViewModel : DialogViewModel<bool>
{
    private readonly IShellLauncher _shell;

    /// <summary>
    /// Creates the dialog for <paramref name="version" />.
    /// </summary>
    public AboutViewModel(string version, IShellLauncher shell)
    {
        _shell = shell;
        Version = version;
        OpenRepositoryCommand = new AsyncRelayCommand(OpenRepositoryAsync);
        CloseCommand = new RelayCommand(() => Close(true));
    }

    /// <inheritdoc />
    public override string Title => $"About {ProductInfo.Name}";

    /// <summary>
    /// The product's name.
    /// </summary>
    public static string ProductName => ProductInfo.DisplayName;

    /// <summary>
    /// QMM's version.
    /// </summary>
    public string Version { get; }

    /// <summary>
    /// The repository's address.
    /// </summary>
    public Uri RepositoryUrl { get; } = new($"https://github.com/{ProductInfo.UpdateRepository}");

    /// <summary>
    /// The license.
    /// </summary>
    public static string License => "MIT License";

    /// <summary>
    /// Why the repository link couldn't be opened, or <see langword="null" />.
    /// </summary>
    public string? LinkError
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasLinkError));
            }
        }
    }

    /// <summary>
    /// Whether <see cref="LinkError" /> is shown.
    /// </summary>
    public bool HasLinkError => LinkError is not null;

    /// <summary>
    /// Opens the repository in the browser.
    /// </summary>
    public ICommand OpenRepositoryCommand { get; }

    /// <summary>
    /// Closes the dialog.
    /// </summary>
    public ICommand CloseCommand { get; }

    private async Task OpenRepositoryAsync()
    {
        try
        {
            await _shell.OpenUrlAsync(RepositoryUrl, CancellationToken.None);
            LinkError = null;
        }
        catch (ShellLaunchException exception)
        {
            LinkError = exception.Message;
        }
    }
}