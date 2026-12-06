using Microsoft.Extensions.DependencyInjection;

using QMM.App.GitHub.Services;
using QMM.App.GitHub.ViewModels;
using QMM.App.GitHub.Views;
using QMM.Core.GitHub.Abstractions;

namespace QMM.App.DependencyInjection;

/// <summary>
/// Registers the GitHub source's UI half (F17): the dialogs behind <see cref="IGitHubChoices" /> and the token row of the Settings
/// window.
/// </summary>
public static class AppGitHubServiceCollectionExtensions
{
    /// <summary>
    /// Adds <see cref="IGitHubChoices" />, the asset picker's view and the Settings window's token row. Needs <c>AddQmmDialogs</c> and
    /// <c>AddQmmAppImport</c> (the mod picker).
    /// </summary>
    public static IServiceCollection AddQmmAppGitHub(this IServiceCollection services)
    {
        services.AddTransient<IGitHubChoices, DialogGitHubChoices>();
        services.AddTransient<GitHubTokenViewModel>();
        services.AddQmmView<AssetPickerViewModel, AssetPickerView>();
        return services;
    }
}