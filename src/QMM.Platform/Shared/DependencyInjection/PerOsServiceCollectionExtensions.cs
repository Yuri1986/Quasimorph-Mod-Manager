using Microsoft.Extensions.DependencyInjection;

namespace QMM.Platform.Shared.DependencyInjection;

/// <summary>
/// Registers one implementation per OS for a service, in place of an <c>if Windows ... else Linux ...</c> block.
/// </summary>
public static class PerOsServiceCollectionExtensions
{
    /// <summary>
    /// Adds <paramref name="windows" /> on Windows or <paramref name="linux" /> on Linux as
    /// <typeparamref name="TService" />, with <paramref name="lifetime" />.
    /// </summary>
    /// <remarks>
    /// The implementations are <see cref="Type" /> arguments, not type parameters, because the platform analyzer
    /// (CA1416) reports a type argument marked for one OS at every call site, even though only the running OS's type
    /// is registered. Both types are checked against <typeparamref name="TService" /> on every OS, so a wrong Windows
    /// type also fails on Linux.
    /// </remarks>
    /// <exception cref="ArgumentException">An implementation doesn't implement <typeparamref name="TService" />, or is
    /// abstract.</exception>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddPerOs<TService>(
        this IServiceCollection services,
        Type windows,
        Type linux,
        ServiceLifetime lifetime)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(linux);
        ThrowIfNotImplementation<TService>(windows, nameof(windows));
        ThrowIfNotImplementation<TService>(linux, nameof(linux));

        var implementation = OperatingSystem.IsWindows() ? windows
            : OperatingSystem.IsLinux() ? linux
            : throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");
        services.Add(new ServiceDescriptor(typeof(TService), implementation, lifetime));
        return services;
    }

    private static void ThrowIfNotImplementation<TService>(Type implementation, string parameterName)
    {
        if (implementation.IsAbstract || !typeof(TService).IsAssignableFrom(implementation))
        {
            throw new ArgumentException(
                $"{implementation} isn't a class that implements {typeof(TService)}.",
                parameterName);
        }
    }
}