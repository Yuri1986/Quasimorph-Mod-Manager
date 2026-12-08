using System.Reflection;
using System.Runtime.CompilerServices;

using QMM.Core;
using QMM.Platform.Shared.DependencyInjection;

namespace QMM.Tests.Unit.Architecture;

/// <summary>
/// Reflection over the three src assemblies for the guardrail checks (ADR 0019): their types and the types each one
/// names in its signatures.
/// </summary>
public abstract class ArchitectureTestBase
{
    private const BindingFlags Declared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static |
        BindingFlags.DeclaredOnly;

    protected static Assembly CoreAssembly { get; } = typeof(ProductInfo).Assembly;

    protected static Assembly PlatformAssembly { get; } = typeof(PlatformServiceCollectionExtensions).Assembly;

    protected static Assembly AppAssembly { get; } = typeof(App.App).Assembly;

    protected static IReadOnlyList<Assembly> SrcAssemblies { get; } = [CoreAssembly, PlatformAssembly, AppAssembly];

    /// <summary>
    /// The types written in QMM's source: no compiler-generated types (closures, state machines, anonymous types) and
    /// nothing outside a <c>QMM.</c> namespace (Avalonia's compiled XAML helpers).
    /// </summary>
    protected static IEnumerable<Type> SourceTypes(Assembly assembly) =>
        assembly.GetTypes().Where(IsSourceType);

    protected static IEnumerable<Type> AllSourceTypes() => SrcAssemblies.SelectMany(SourceTypes);

    /// <summary>
    /// Whether <paramref name="type" />'s namespace has <paramref name="segment" /> as one of its dot-separated parts.
    /// </summary>
    protected static bool InNamespace(Type type, string segment) =>
        type.Namespace?.Split('.').Contains(segment, StringComparer.Ordinal) == true;

    /// <summary>
    /// Every type <paramref name="type" /> names in its base type, interfaces, fields, properties, events, constructor
    /// and method signatures, with generic arguments, array and by-ref element types unwrapped.
    /// </summary>
    protected static IReadOnlySet<Type> ReferencedTypes(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        var direct = new List<Type>();
        if (type.BaseType is not null)
        {
            direct.Add(type.BaseType);
        }

        direct.AddRange(type.GetInterfaces());
        direct.AddRange(type.GetFields(Declared).Select(f => f.FieldType));
        direct.AddRange(type.GetProperties(Declared).Select(p => p.PropertyType));
        direct.AddRange(type.GetEvents(Declared).Select(e => e.EventHandlerType).OfType<Type>());
        foreach (var constructor in type.GetConstructors(Declared))
        {
            direct.AddRange(constructor.GetParameters().Select(p => p.ParameterType));
        }

        foreach (var method in type.GetMethods(Declared))
        {
            direct.Add(method.ReturnType);
            direct.AddRange(method.GetParameters().Select(p => p.ParameterType));
        }

        var result = new HashSet<Type>();
        foreach (var named in direct)
        {
            Unwrap(named, result);
        }

        result.Remove(type);
        return result;
    }

    private static bool IsSourceType(Type type) =>
        type.Namespace?.StartsWith("QMM.", StringComparison.Ordinal) == true &&
        !type.IsDefined(typeof(CompilerGeneratedAttribute), false) &&
        !type.Name.Contains('<', StringComparison.Ordinal);

    private static void Unwrap(Type type, HashSet<Type> result)
    {
        if (type.HasElementType)
        {
            Unwrap(type.GetElementType()!, result);
            return;
        }

        if (type.IsGenericParameter)
        {
            return;
        }

        if (type.IsGenericType)
        {
            result.Add(type.GetGenericTypeDefinition());
            foreach (var argument in type.GetGenericArguments())
            {
                Unwrap(argument, result);
            }

            return;
        }

        result.Add(type);
    }
}