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
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(linux);
        return services.AddPerOs<TService>([windows], [linux], lifetime);
    }

    /// <summary>
    /// Adds the implementations in <paramref name="windows" /> on Windows or those in <paramref name="linux" /> on
    /// Linux as <typeparamref name="TService" />, in order, each with <paramref name="lifetime" />. For a service
    /// resolved as a list (the system trashes, tried in order).
    /// </summary>
    /// <remarks>The implementations are <see cref="Type" /> arguments for the reason given on the single-type
    /// overload; every type is checked on every OS.</remarks>
    /// <exception cref="ArgumentException">An implementation doesn't implement <typeparamref name="TService" />, or is
    /// abstract.</exception>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddPerOs<TService>(
        this IServiceCollection services,
        IReadOnlyList<Type> windows,
        IReadOnlyList<Type> linux,
        ServiceLifetime lifetime)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(linux);
        foreach (var type in windows)
        {
            ThrowIfNotImplementation<TService>(type, nameof(windows));
        }

        foreach (var type in linux)
        {
            ThrowIfNotImplementation<TService>(type, nameof(linux));
        }

        foreach (var implementation in ForRunningOs(windows, linux))
        {
            services.Add(new ServiceDescriptor(typeof(TService), implementation, lifetime));
        }

        return services;
    }

    /// <summary>
    /// Adds <paramref name="windows" /> on Windows or <paramref name="linux" /> on Linux as the singleton instance of
    /// <typeparamref name="TService" />: for constant values that differ per OS. The container doesn't dispose it.
    /// </summary>
    /// <exception cref="PlatformNotSupportedException">The OS isn't Windows or Linux.</exception>
    public static IServiceCollection AddPerOs<TService>(this IServiceCollection services, TService windows, TService linux)
        where TService : class
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(linux);
        services.AddSingleton(ForRunningOs(windows, linux));
        return services;
    }

    private static T ForRunningOs<T>(T windows, T linux) =>
        OperatingSystem.IsWindows() ? windows
        : OperatingSystem.IsLinux() ? linux
        : throw new PlatformNotSupportedException("QMM runs on Windows and Linux.");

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