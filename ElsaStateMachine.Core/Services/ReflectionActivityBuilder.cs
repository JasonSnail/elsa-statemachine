using System.Reflection;
using Elsa.Workflows;
using Elsa.Workflows.Activities;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Attributes;
using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Automatically discovers and registers Activity types using reflection.
/// Scans assemblies for classes with [ActivityDefinition] attribute.
/// </summary>
public class ReflectionActivityBuilder : IActivityBuilder
{
    private readonly Dictionary<string, ActivityRegistration> _registrations;
    private readonly IServiceProvider _serviceProvider;

    /// <summary>
    /// Creates a new ReflectionActivityBuilder that scans the provided assemblies.
    /// </summary>
    /// <param name="serviceProvider">Service provider for dependency injection.</param>
    /// <param name="assemblies">Assemblies to scan for Activity types.</param>
    public ReflectionActivityBuilder(IServiceProvider serviceProvider, params Assembly[] assemblies)
    {
        _serviceProvider = serviceProvider;
        _registrations = new Dictionary<string, ActivityRegistration>(StringComparer.OrdinalIgnoreCase);

        // Register built-in Elsa activities
        RegisterBuiltInActivities();

        // Scan provided assemblies for [ActivityDefinition] marked classes
        foreach (var assembly in assemblies)
        {
            ScanAssembly(assembly);
        }
    }

    /// <summary>
    /// Creates an Activity instance from its type name and properties dictionary.
    /// </summary>
    public IActivity Create(string activityType, Dictionary<string, object>? props)
    {
        if (!_registrations.TryGetValue(activityType, out var registration))
        {
            throw new NotSupportedException(
                $"Activity type '{activityType}' is not registered. " +
                $"Available types: {string.Join(", ", _registrations.Keys)}");
        }

        return registration.Factory(props, _serviceProvider);
    }

    /// <summary>
    /// Checks if this builder can create the specified activity type.
    /// </summary>
    public bool CanCreate(string activityType) => _registrations.ContainsKey(activityType);

    /// <summary>
    /// Gets all registered activity type names.
    /// </summary>
    public IEnumerable<string> GetRegisteredTypes() => _registrations.Keys;

    #region Private Methods

    private void RegisterBuiltInActivities()
    {
        // Built-in Elsa activities that don't have [ActivityDefinition]
        _registrations["WriteLine"] = new ActivityRegistration(
            typeof(WriteLine),
            (props, _) => new WriteLine(GetPropString(props, "Text", "")));

        _registrations["Sequence"] = new ActivityRegistration(
            typeof(Sequence),
            (_, _) => new Sequence());

        _registrations["Inline"] = new ActivityRegistration(
            typeof(Inline),
            (_, _) => new Inline(_ => { }));
    }

    private void ScanAssembly(Assembly assembly)
    {
        try
        {
            var activityTypes = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t => t.GetCustomAttribute<ActivityDefinitionAttribute>() != null)
                .Where(t => typeof(IActivity).IsAssignableFrom(t));

            foreach (var type in activityTypes)
            {
                RegisterActivityType(type);
            }
        }
        catch (ReflectionTypeLoadException ex)
        {
            // Handle assembly loading issues gracefully
            foreach (var loaderEx in ex.LoaderExceptions.Where(e => e != null))
            {
                Console.WriteLine($"[ReflectionActivityBuilder] Warning: {loaderEx!.Message}");
            }
        }
    }

    private void RegisterActivityType(Type type)
    {
        var attr = type.GetCustomAttribute<ActivityDefinitionAttribute>()!;
        var typeName = attr.TypeName ?? type.Name;

        // Build property mappings
        var propertyMappings = BuildPropertyMappings(type, attr.PropertyMappings);

        _registrations[typeName] = new ActivityRegistration(type, (props, sp) =>
        {
            var instance = (IActivity)Activator.CreateInstance(type)!;
            ApplyProperties(instance, props, propertyMappings);
            return instance;
        });

        Console.WriteLine($"[ReflectionActivityBuilder] Registered: {typeName} -> {type.FullName}");
    }

    private static Dictionary<string, PropertyInfo> BuildPropertyMappings(Type type, string[]? customMappings)
    {
        var mappings = new Dictionary<string, PropertyInfo>(StringComparer.OrdinalIgnoreCase);

        // Get all public instance properties with setters
        var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanWrite);

        foreach (var prop in properties)
        {
            // Map by property name (case-insensitive)
            mappings[prop.Name] = prop;
        }

        // Apply custom mappings if provided
        if (customMappings != null)
        {
            foreach (var mapping in customMappings)
            {
                var parts = mapping.Split(':');
                if (parts.Length == 2)
                {
                    var jsonName = parts[0].Trim();
                    var propName = parts[1].Trim();
                    var prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance);
                    if (prop != null)
                    {
                        mappings[jsonName] = prop;
                    }
                }
            }
        }

        return mappings;
    }

    private static void ApplyProperties(
        IActivity activity,
        Dictionary<string, object>? props,
        Dictionary<string, PropertyInfo> propertyMappings)
    {
        if (props == null) return;

        foreach (var (key, value) in props)
        {
            if (!propertyMappings.TryGetValue(key, out var property)) continue;

            try
            {
                SetPropertyValue(activity, property, value);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ReflectionActivityBuilder] Warning: Failed to set {key}: {ex.Message}");
            }
        }
    }

    private static void SetPropertyValue(object target, PropertyInfo property, object value)
    {
        var propertyType = property.PropertyType;

        // Handle Input<T> properties (Elsa's input wrapper)
        if (propertyType.IsGenericType &&
            propertyType.GetGenericTypeDefinition() == typeof(Input<>))
        {
            var innerType = propertyType.GetGenericArguments()[0];
            
            // Handle nullable inner types (Input<string?>)
            var actualInnerType = Nullable.GetUnderlyingType(innerType) ?? innerType;
            var convertedValue = ConvertValue(value, actualInnerType);
            
            // Use the generic CreateInput method
            var createMethod = typeof(ReflectionActivityBuilder)
                .GetMethod(nameof(CreateInputValue), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(innerType);
            
            var inputInstance = createMethod.Invoke(null, new[] { convertedValue });
            property.SetValue(target, inputInstance);
        }
        // Handle regular properties
        else
        {
            var convertedValue = ConvertValue(value, propertyType);
            property.SetValue(target, convertedValue);
        }
    }

    /// <summary>
    /// Creates an Input&lt;T&gt; instance with the specified value.
    /// This method is called via reflection to handle different T types.
    /// </summary>
    private static Input<T> CreateInputValue<T>(object? value)
    {
        if (value == null)
            return new Input<T>(new Elsa.Expressions.Models.Literal<T>(default!));
        
        return new Input<T>(new Elsa.Expressions.Models.Literal<T>((T)value));
    }

    private static object? ConvertValue(object value, Type targetType)
    {
        if (value == null) return null;

        var stringValue = value.ToString();
        if (stringValue == null) return null;

        // Handle nullable types
        var underlyingType = Nullable.GetUnderlyingType(targetType) ?? targetType;

        // Handle common types
        if (underlyingType == typeof(string)) return stringValue;
        if (underlyingType == typeof(int)) return int.Parse(stringValue);
        if (underlyingType == typeof(long)) return long.Parse(stringValue);
        if (underlyingType == typeof(double)) return double.Parse(stringValue);
        if (underlyingType == typeof(bool)) return bool.Parse(stringValue);
        if (underlyingType == typeof(Guid)) return Guid.Parse(stringValue);
        if (underlyingType.IsEnum) return Enum.Parse(underlyingType, stringValue, ignoreCase: true);

        // Fallback to Convert.ChangeType
        return Convert.ChangeType(value, underlyingType);
    }

    private static string GetPropString(Dictionary<string, object>? props, string key, string defaultValue)
    {
        if (props?.TryGetValue(key, out var value) == true)
            return value?.ToString() ?? defaultValue;
        return defaultValue;
    }

    #endregion

    /// <summary>
    /// Internal record to store activity registration information.
    /// </summary>
    private record ActivityRegistration(
        Type ActivityType,
        Func<Dictionary<string, object>?, IServiceProvider, IActivity> Factory);
}
