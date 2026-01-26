using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models.Schema;
using System.Text.Json;

namespace ElsaStateMachine.Core.Api;

/// <summary>
/// REST API endpoints for workflow management and preview.
/// </summary>
public static class WorkflowApiEndpoints
{
    /// <summary>
    /// Maps all workflow API endpoints to the application.
    /// Call this in your ASP.NET Core application's endpoint configuration.
    /// </summary>
    public static IEndpointRouteBuilder MapWorkflowApi(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/workflow")
            .WithTags("Workflow");

        // GET /api/workflow/preview/{workflowId}
        // Converts a workflow definition to Elsa DSL format
        group.MapGet("/preview/{workflowId}", GetWorkflowPreview)
            .WithName("GetWorkflowPreview")
            .WithSummary("Get Elsa DSL preview of a workflow")
            .WithDescription("Converts a custom workflow definition to Elsa 3.x DSL format for visualization.")
            .Produces<WorkflowPreviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        // POST /api/workflow/preview
        // Converts a workflow definition JSON directly to Elsa DSL
        group.MapPost("/preview", ConvertToElsaDsl)
            .WithName("ConvertToElsaDsl")
            .WithSummary("Convert workflow JSON to Elsa DSL")
            .WithDescription("Takes a custom workflow definition JSON and returns Elsa 3.x DSL format.")
            .Produces<WorkflowPreviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        // GET /api/workflow/activities
        // Lists all registered activity types
        group.MapGet("/activities", GetRegisteredActivities)
            .WithName("GetRegisteredActivities")
            .WithSummary("List registered activity types")
            .WithDescription("Returns all activity types that can be used in workflow definitions.")
            .Produces<ActivityListResponse>(StatusCodes.Status200OK);

        // POST /api/workflow/validate
        // Validates a workflow definition
        group.MapPost("/validate", ValidateWorkflow)
            .WithName("ValidateWorkflow")
            .WithSummary("Validate a workflow definition")
            .WithDescription("Validates a workflow definition JSON and returns any errors or warnings.")
            .Produces<ValidationResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest);

        // GET /api/workflow/configs
        // Lists all available workflow configurations
        group.MapGet("/configs", GetWorkflowConfigs)
            .WithName("GetWorkflowConfigs")
            .WithSummary("List workflow configurations")
            .WithDescription("Returns all workflow configuration files in the configs directory.")
            .Produces<WorkflowConfigListResponse>(StatusCodes.Status200OK);

        return endpoints;
    }

    #region Endpoint Handlers

    private static async Task<IResult> GetWorkflowPreview(
        string workflowId,
        IDynamicWorkflowFactory factory,
        IWorkflowDslConverter converter)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "configs", $"{workflowId}.json");
        
        if (!File.Exists(configPath))
        {
            // Try with _StateMachine suffix
            configPath = Path.Combine(AppContext.BaseDirectory, "configs", $"{workflowId}_StateMachine.json");
            if (!File.Exists(configPath))
            {
                return Results.NotFound(new { error = $"Workflow configuration '{workflowId}' not found." });
            }
        }

        var json = await File.ReadAllTextAsync(configPath);
        var definition = factory.ParseDefinition(json);
        var elsaDsl = converter.ConvertToElsaDsl(definition);

        return Results.Ok(new WorkflowPreviewResponse
        {
            WorkflowId = definition.WorkflowId,
            OriginalFormat = definition,
            ElsaDsl = JsonSerializer.Deserialize<object>(elsaDsl)
        });
    }

    private static IResult ConvertToElsaDsl(
        WorkflowDefinition definition,
        IWorkflowDslConverter converter)
    {
        try
        {
            var elsaDsl = converter.ConvertToElsaDsl(definition);

            return Results.Ok(new WorkflowPreviewResponse
            {
                WorkflowId = definition.WorkflowId,
                OriginalFormat = definition,
                ElsaDsl = JsonSerializer.Deserialize<object>(elsaDsl)
            });
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static IResult GetRegisteredActivities(IActivityBuilder activityBuilder)
    {
        var types = activityBuilder.GetRegisteredTypes().ToList();

        return Results.Ok(new ActivityListResponse
        {
            Count = types.Count,
            ActivityTypes = types.Select(t => new ActivityTypeInfo
            {
                TypeName = t,
                Description = GetActivityDescription(t)
            }).ToList()
        });
    }

    private static IResult ValidateWorkflow(
        WorkflowDefinition definition,
        IWorkflowSchemaValidator validator)
    {
        try
        {
            var result = validator.Validate(definition);

            return Results.Ok(new ValidationResponse
            {
                IsValid = result.IsValid,
                Errors = result.Errors.Select(e => new ValidationItem
                {
                    Code = e.Code,
                    Message = e.Message
                }).ToList(),
                Warnings = result.Warnings.Select(w => new ValidationItem
                {
                    Code = w.Code,
                    Message = w.Message
                }).ToList()
            });
        }
        catch (Exception ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }

    private static IResult GetWorkflowConfigs()
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "configs");
        
        if (!Directory.Exists(configPath))
        {
            return Results.Ok(new WorkflowConfigListResponse { Configs = new List<WorkflowConfigInfo>() });
        }

        var configs = Directory.GetFiles(configPath, "*.json")
            .Where(f => !f.EndsWith(".schema.json", StringComparison.OrdinalIgnoreCase))
            .Select(f => new WorkflowConfigInfo
            {
                FileName = Path.GetFileName(f),
                FilePath = f,
                LastModified = File.GetLastWriteTimeUtc(f)
            })
            .ToList();

        return Results.Ok(new WorkflowConfigListResponse { Configs = configs });
    }

    private static string GetActivityDescription(string typeName)
    {
        return typeName switch
        {
            "WriteLine" => "Writes text to the console output",
            "Sequence" => "Container that executes child activities in sequence",
            "UpdateSemiState" => "Updates semiconductor state (SEMI E9/E87/E40)",
            "WaitGemEvent" => "Waits for a GEM signal event",
            "DispatchWorkflow" => "Dispatches a child workflow",
            "Inline" => "Executes inline code",
            _ => $"Custom activity: {typeName}"
        };
    }

    #endregion
}

#region Response Models

public class WorkflowPreviewResponse
{
    public string WorkflowId { get; set; } = "";
    public object? OriginalFormat { get; set; }
    public object? ElsaDsl { get; set; }
}

public class ActivityListResponse
{
    public int Count { get; set; }
    public List<ActivityTypeInfo> ActivityTypes { get; set; } = new();
}

public class ActivityTypeInfo
{
    public string TypeName { get; set; } = "";
    public string Description { get; set; } = "";
}

public class ValidationResponse
{
    public bool IsValid { get; set; }
    public List<ValidationItem> Errors { get; set; } = new();
    public List<ValidationItem> Warnings { get; set; } = new();
}

public class ValidationItem
{
    public string Code { get; set; } = "";
    public string Message { get; set; } = "";
}

public class WorkflowConfigListResponse
{
    public List<WorkflowConfigInfo> Configs { get; set; } = new();
}

public class WorkflowConfigInfo
{
    public string FileName { get; set; } = "";
    public string FilePath { get; set; } = "";
    public DateTime LastModified { get; set; }
}

#endregion
