using ElsaStateMachine.Core.Models.Schema;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Validates workflow definition JSON schemas before loading.
/// Detects invalid configurations, unreachable nodes, and invalid transitions.
/// </summary>
public interface IWorkflowSchemaValidator
{
    /// <summary>
    /// Validates a workflow definition and returns validation results.
    /// </summary>
    /// <param name="definition">The workflow definition to validate</param>
    /// <returns>Validation result with errors and warnings</returns>
    SchemaValidationResult Validate(WorkflowDefinition definition);

    /// <summary>
    /// Validates a workflow definition and throws if invalid.
    /// </summary>
    /// <param name="definition">The workflow definition to validate</param>
    /// <exception cref="WorkflowSchemaValidationException">Thrown when validation fails</exception>
    void ValidateOrThrow(WorkflowDefinition definition);
}

/// <summary>
/// Result of schema validation.
/// </summary>
public class SchemaValidationResult
{
    public bool IsValid => Errors.Count == 0;
    public List<ValidationError> Errors { get; set; } = new();
    public List<ValidationWarning> Warnings { get; set; } = new();

    public static SchemaValidationResult Success() => new();

    public void AddError(string code, string message)
    {
        Errors.Add(new ValidationError { Code = code, Message = message });
    }

    public void AddWarning(string code, string message)
    {
        Warnings.Add(new ValidationWarning { Code = code, Message = message });
    }
}

public class ValidationError
{
    public required string Code { get; set; }
    public required string Message { get; set; }
}

public class ValidationWarning
{
    public required string Code { get; set; }
    public required string Message { get; set; }
}

/// <summary>
/// Exception thrown when workflow schema validation fails.
/// </summary>
public class WorkflowSchemaValidationException : Exception
{
    public SchemaValidationResult ValidationResult { get; }

    public WorkflowSchemaValidationException(SchemaValidationResult result)
        : base($"Workflow schema validation failed with {result.Errors.Count} error(s): " +
               string.Join("; ", result.Errors.Select(e => e.Message)))
    {
        ValidationResult = result;
    }
}
