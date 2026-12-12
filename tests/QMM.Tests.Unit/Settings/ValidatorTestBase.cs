using Microsoft.Extensions.DependencyInjection;

using NSubstitute;

using QMM.Core.Settings.Abstractions;
using QMM.Core.Settings.Models;
using QMM.Core.SteamCmd.Models;

namespace QMM.Tests.Unit.Settings;

/// <summary>
/// Validators from the real container over the fake file system. <see cref="Probe" /> reports every folder writable
/// unless a test says no.
/// </summary>
public abstract class ValidatorTestBase : SettingsTestBase, IDisposable
{
    private readonly List<ServiceProvider> _containers = [];

    protected ValidatorTestBase()
    {
        Probe.CanWrite(Arg.Any<string>()).Returns(true);
        ConfigureServices = services =>
        {
            services.AddSingleton(Probe);
            services.AddSingleton(SteamCmd);
        };
    }

    protected IWriteAccessProbe Probe { get; } = Substitute.For<IWriteAccessProbe>();

    protected SteamCmdPlatform SteamCmd { get; set; } = new("steamcmd.sh", new Uri("https://steamcmd.invalid/steamcmd.tar.gz"), null);

    public void Dispose()
    {
        foreach (var container in _containers)
        {
            container.Dispose();
        }

        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Returns the validator the container registers for <paramref name="key" />, over <see cref="Probe" /> and
    /// <see cref="SteamCmd" /> as they are now.
    /// </summary>
    protected ISettingValidator Validator(SettingKey key)
    {
        var services = BuildServices();
        _containers.Add(services);
        return services.GetServices<ISettingValidator>().Single(validator => validator.Key == key);
    }

    protected SettingValidationResult Validate(SettingKey key, QmmSettings settings) => Validator(key).Validate(settings);
}