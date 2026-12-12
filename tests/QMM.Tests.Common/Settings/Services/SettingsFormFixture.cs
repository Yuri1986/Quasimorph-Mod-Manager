using System.IO.Abstractions;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using QMM.App.DependencyInjection;
using QMM.App.DesktopIntegration.ViewModels;
using QMM.App.Dialogs.Abstractions;
using QMM.App.Game.Abstractions;
using QMM.App.GitHub.ViewModels;
using QMM.App.Settings.Abstractions;
using QMM.App.Settings.Services;
using QMM.App.Settings.ViewModels;
using QMM.App.Setup.Abstractions;
using QMM.App.Setup.Services;
using QMM.App.Setup.ViewModels;
using QMM.App.Shell.Abstractions;
using QMM.App.SteamCmd.ViewModels;
using QMM.App.Theme.Abstractions;
using QMM.App.Theme.Services;
using QMM.App.Threading.Abstractions;
using QMM.App.Threading.Services;
using QMM.Core.AppData.Abstractions;
using QMM.Core.DependencyInjection;
using QMM.Core.DesktopIntegration.Abstractions;
using QMM.Core.GameDetection.Abstractions;
using QMM.Core.GitHub.Abstractions;
using QMM.Core.Host.Abstractions;
using QMM.Core.SteamCmd.Abstractions;
using QMM.Core.SteamCmd.Models;
using QMM.Core.Time.Abstractions;
using QMM.Core.Workshop.Abstractions;
using QMM.Core.Workshop.Services;
using QMM.Tests.Common.AppData.Services;
using QMM.Tests.Common.DesktopIntegration.Services;
using QMM.Tests.Common.Dialogs.Services;
using QMM.Tests.Common.Game.Services;
using QMM.Tests.Common.GameDetection.Services;
using QMM.Tests.Common.GitHub.Services;
using QMM.Tests.Common.Host.Services;
using QMM.Tests.Common.Shell.Services;
using QMM.Tests.Common.SteamCmd.Services;
using QMM.Tests.Common.Storage.Services;
using QMM.Tests.Common.Theme.Services;
using QMM.Tests.Common.Threading.Services;
using QMM.Tests.Common.Time.Services;

namespace QMM.Tests.Common.Settings.Services;

/// <summary>
/// The real settings services (validators, store, configuration) on a fake file system, with fake detectors, picker,
/// dialogs and game actions, for testing the Settings window and the first-run wizard without a display.
/// </summary>
public sealed class SettingsFormFixture : IDisposable
{
    private ServiceProvider? _services;

    /// <summary>
    /// Creates the fixture with an empty fake file system.
    /// </summary>
    public SettingsFormFixture()
    {
        Root = FileSystem.Path.Combine(FileSystem.Path.GetTempPath(), "qmm-forms");
        AppData = FileSystem.Path.Combine(Root, "app-data");
        SettingsFile = FileSystem.Path.Combine(AppData, "settings.json");
        SteamCmd = new FakeSteamCmdBootstrapper(FileSystem);
    }

    /// <summary>
    /// The fake file system.
    /// </summary>
    public FakeFileSystem FileSystem { get; } = new();

    /// <summary>
    /// A folder under which tests create what they need.
    /// </summary>
    public string Root { get; }

    /// <summary>
    /// The <c>&lt;AppData&gt;</c> folder.
    /// </summary>
    public string AppData { get; }

    /// <summary>
    /// The path of <c>settings.json</c>.
    /// </summary>
    public string SettingsFile { get; }

    /// <summary>
    /// The game folder detector.
    /// </summary>
    public FakeFolderLocator GameLocator { get; } = new();

    /// <summary>
    /// The game data folder detector.
    /// </summary>
    public FakeFolderLocator GameDataLocator { get; } = new();

    /// <summary>
    /// The folder picker.
    /// </summary>
    public ScriptedFilePicker Picker { get; } = new();

    /// <summary>
    /// The dialogs shown.
    /// </summary>
    public RecordingDialogService Dialogs { get; } = new();

    /// <summary>
    /// The game actions run.
    /// </summary>
    public RecordingGameActions Game { get; } = new();

    /// <summary>
    /// "Downloads" SteamCMD into the fake file system.
    /// </summary>
    public FakeSteamCmdBootstrapper SteamCmd { get; }

    /// <summary>
    /// Answers "Check SteamCMD".
    /// </summary>
    public FakeSteamCmdHealthChecker SteamCmdCheck { get; } = new();

    /// <summary>
    /// The container, built on first use.
    /// </summary>
    public ServiceProvider Services => _services ??= Build();

    /// <summary>
    /// A new first-run wizard (detection not run yet).
    /// </summary>
    public FirstRunWizardViewModel CreateWizard() => Services.GetRequiredService<FirstRunWizardViewModel>();

    /// <summary>
    /// A first-run wizard opener over <see cref="CreateWizard" />, <see cref="Dialogs" /> and <see cref="Appearance" />,
    /// with a gate of its own.
    /// </summary>
    public FirstRunWizardOpener CreateWizardOpener(IFirstRunWizardFollowUp followUp) =>
        CreateWizardOpener(followUp, new ExclusiveGate(), Dialogs, Appearance);

    /// <summary>
    /// A first-run wizard opener over <see cref="CreateWizard" /> and the given parts.
    /// </summary>
    public FirstRunWizardOpener CreateWizardOpener(
        IFirstRunWizardFollowUp followUp,
        IExclusiveGate gate,
        IDialogService dialogs,
        IAppearanceSync appearance) =>
        new(CreateWizard, dialogs, appearance, followUp, gate, NullLogger<FirstRunWizardOpener>.Instance);

    /// <summary>
    /// A new Settings window view model.
    /// </summary>
    public SettingsWindowViewModel CreateSettingsWindow() => Services.GetRequiredService<SettingsWindowViewModel>();

    /// <summary>
    /// Creates a valid game folder (<c>Quasimorph.exe</c> and <c>Quasimorph_Data/</c>) under <see cref="Root" />.
    /// </summary>
    public string CreateGameFolder(string name = "Quasimorph", bool withMods = true)
    {
        var folder = CreateFolder(name);
        FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(folder, "Quasimorph_Data"));
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "Quasimorph.exe"), string.Empty);
        if (withMods)
        {
            FileSystem.Directory.CreateDirectory(FileSystem.Path.Combine(folder, "mods"));
        }

        return folder;
    }

    /// <summary>
    /// Creates a valid game data folder (with <c>Player.log</c>) under <see cref="Root" />.
    /// </summary>
    public string CreateGameDataFolder(string name = "LocalLow")
    {
        var folder = CreateFolder(name);
        FileSystem.File.WriteAllText(FileSystem.Path.Combine(folder, "Player.log"), string.Empty);
        return folder;
    }

    /// <summary>
    /// Creates an empty folder under <see cref="Root" />.
    /// </summary>
    public string CreateFolder(string name)
    {
        var folder = FileSystem.Path.Combine(Root, name);
        FileSystem.Directory.CreateDirectory(folder);
        return folder;
    }

    /// <summary>
    /// Writes <c>settings.json</c>; call it before the first use of <see cref="Services" />.
    /// </summary>
    public void WriteSettingsFile(string json)
    {
        FileSystem.Directory.CreateDirectory(AppData);
        FileSystem.File.WriteAllText(SettingsFile, json);
    }

    /// <summary>
    /// The content of <c>settings.json</c>, or <see langword="null" /> when it doesn't exist.
    /// </summary>
    public string? ReadSettingsFile() =>
        FileSystem.File.Exists(SettingsFile) ? FileSystem.File.ReadAllText(SettingsFile) : null;

    /// <summary>
    /// Records the folders the folder editors' Open buttons open.
    /// </summary>
    public RecordingFolderOpener Folders { get; } = new();

    /// <summary>
    /// Records the wizard's look previews.
    /// </summary>
    public RecordingAppearanceSync Appearance { get; } = new();

    /// <summary>
    /// The GitHub token storage behind the Settings window's token row.
    /// </summary>
    public FakeGitHubTokenStore GitHubToken { get; } = new();

    /// <summary>
    /// The desktop entries behind the wizard's and the Settings window's desktop integration switches.
    /// </summary>
    public FakeDesktopIntegration Desktop { get; } = new();

    /// <summary>
    /// The forms' debouncer. It validates at once by default, as if typing had paused; set
    /// <see cref="ManualDebouncer.RunsAtOnce" /> to <see langword="false" /> to test what happens while typing goes on.
    /// </summary>
    public ManualDebouncer Debouncer { get; } = new() { RunsAtOnce = true };

    /// <summary>
    /// Changes the registrations after the fixture's own, before the container is built (for example to replace the
    /// settings store).
    /// </summary>
    public Action<IServiceCollection>? ConfigureServices { get; set; }

    /// <inheritdoc />
    public void Dispose() => _services?.Dispose();

    private ServiceProvider Build()
    {
        var services = new ServiceCollection();
        services.AddQmmCore();
        services.AddQmmAppData(null);
        services.AddQmmSettings([]);
        services.AddTransient<IWorkshopUrls, WorkshopUrls>();
        services.AddSingleton<IFileSystem>(FileSystem);
        services.AddSingleton<IClock>(new FakeClock());
        services.AddSingleton<ISystemEnvironment>(new FakeSystemEnvironment());
        services.AddSingleton<IAppDataLocation>(new FixedAppDataLocation(AppData));
        services.AddSingleton(new SteamCmdPlatform("steamcmd.sh", new Uri("https://steamcmd.invalid/steamcmd_test.tar.gz"), "Install the 32-bit libraries."));
        services.AddSingleton(typeof(ILogger<>), typeof(NullLogger<>));
        services.AddSingleton<IGameLocator>(GameLocator);
        services.AddSingleton<IGameDataLocator>(GameDataLocator);
        services.AddSingleton<IFilePickerService>(Picker);
        services.AddSingleton<IDialogService>(Dialogs);
        services.AddSingleton<IGameActions>(Game);
        services.AddSingleton<IFolderOpener>(Folders);
        services.AddSingleton<IAppearanceSync>(Appearance);
        services.AddTransient<IAccentPalette, AccentPalette>();
        services.AddTransient<ISettingEditorFactory, SettingEditorFactory>();
        services.AddTransient<ISettingsDraftValidator, SettingsDraftValidator>();
        services.AddTransient<ISettingsFormSaver, SettingsFormSaver>();
        services.AddTransient<IFormFolderCreator, FormFolderCreator>();
        services.AddTransient<SettingsWindowViewModel>();
        services.AddSingleton<IGitHubTokenStore>(GitHubToken);
        services.AddTransient<GitHubTokenViewModel>();
        services.AddTransient<FirstRunWizardViewModel>();
        services.AddSingleton<ISteamCmdBootstrapper>(SteamCmd);
        services.AddSingleton<ISteamCmdHealthChecker>(SteamCmdCheck);
        services.AddSingleton<IUiDispatcher>(new ImmediateUiDispatcher());
        services.AddSingleton<IDebouncer>(Debouncer);
        services.AddTransient<SteamCmdDownloadViewModel>();
        services.AddSingleton<IDesktopIntegration>(Desktop);
        services.AddTransient<DesktopIntegrationViewModel>();
        ConfigureServices?.Invoke(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }
}