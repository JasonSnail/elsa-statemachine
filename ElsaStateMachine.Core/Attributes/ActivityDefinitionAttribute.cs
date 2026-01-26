namespace ElsaStateMachine.Core.Attributes;

/// <summary>
/// Marks an Activity class as auto-registerable for DynamicWorkflowFactory.
/// Activities with this attribute will be discovered via reflection and
/// automatically registered in the activity builder.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public class ActivityDefinitionAttribute : Attribute
{
    /// <summary>
    /// The type name used in JSON config (e.g., "UpdateSemiState").
    /// If not specified, uses the class name.
    /// </summary>
    public string? TypeName { get; set; }

    /// <summary>
    /// Property mapping configuration.
    /// Format: "JsonPropName:CSharpPropertyName" pairs.
    /// </summary>
    public string[]? PropertyMappings { get; set; }

    /// <summary>
    /// Creates a new ActivityDefinitionAttribute with optional type name.
    /// </summary>
    /// <param name="typeName">The type name to use in JSON config.</param>
    public ActivityDefinitionAttribute(string? typeName = null)
    {
        TypeName = typeName;
    }
}
