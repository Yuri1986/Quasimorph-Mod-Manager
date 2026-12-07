using Microsoft.Extensions.DependencyInjection;

using QMM.Platform.Shared.DependencyInjection;

using TUnit.Core.Enums;

namespace QMM.Tests.Unit.Composition.WhenRegisteringPerOs;

public sealed class ShouldRegisterTheRunningOsImplementation
{
    private readonly ServiceCollection _services = new();

    [Test]
    [RunOn(OS.Windows)]
    public async Task OnWindows()
    {
        _services.AddPerOs<IService>(typeof(WindowsService), typeof(LinuxService), ServiceLifetime.Transient);

        await Assert.That(_services.Single().ImplementationType).IsEqualTo(typeof(WindowsService));
    }

    [Test]
    [RunOn(OS.Linux)]
    public async Task OnLinux()
    {
        _services.AddPerOs<IService>(typeof(WindowsService), typeof(LinuxService), ServiceLifetime.Transient);

        await Assert.That(_services.Single().ImplementationType).IsEqualTo(typeof(LinuxService));
    }

    [Test]
    [Arguments(ServiceLifetime.Transient)]
    [Arguments(ServiceLifetime.Singleton)]
    public async Task WithTheGivenLifetime(ServiceLifetime lifetime)
    {
        _services.AddPerOs<IService>(typeof(WindowsService), typeof(LinuxService), lifetime);

        var registration = _services.Single();
        await Assert.That(registration.ServiceType).IsEqualTo(typeof(IService));
        await Assert.That(registration.Lifetime).IsEqualTo(lifetime);
    }

    [Test]
    public async Task ButRejectAWindowsTypeThatIsNotAnImplementation()
    {
        await Assert.That(() => _services.AddPerOs<IService>(typeof(OtherType), typeof(LinuxService), ServiceLifetime.Transient))
            .Throws<ArgumentException>();
    }

    [Test]
    public async Task ButRejectALinuxTypeThatIsNotAnImplementation()
    {
        await Assert.That(() => _services.AddPerOs<IService>(typeof(WindowsService), typeof(OtherType), ServiceLifetime.Transient))
            .Throws<ArgumentException>();
    }

    private interface IService;

    private sealed class OtherType;

    private sealed class WindowsService : IService;

    private sealed class LinuxService : IService;
}