using Elsa.Extensions;
using Elsa.Workflows;
using Elsa.Workflows.Attributes;
using Elsa.Workflows.Models;
using ElsaStateMachine.Core.Attributes;
using ElsaStateMachine.Core.Interfaces;
using System.Threading.Tasks;

namespace ElsaStateMachine.Workflows.Activities;

/// <summary>
/// Updates the state of a semiconductor entity (Equipment, Carrier, Lot, Wafer).
/// Includes state transition validation according to SEMI E9/E87/E40 standards
/// and audit logging for compliance.
/// </summary>
[ActivityDefinition("UpdateSemiState")]
[Activity("ElsaStateMachine.UpdateSemiState", "Gem", "Updates the semiconductor state with validation.", Kind = ActivityKind.Task)]
public class UpdateSemiState : Activity
{
    [Input(Description = "The ID of the entity (Equipment, Carrier, Lot, Wafer).")]
    public Input<string> EntityId { get; set; } = default!;

    [Input(Description = "The type of entity: Equipment, Carrier, Lot, or Wafer.")]
    public Input<string> EntityType { get; set; } = default!;

    [Input(Description = "The new state.")]
    public Input<string> State { get; set; } = default!;

    [Input(Description = "Optional: What triggered this state change (e.g., CEID:SignalName)")]
    public Input<string?> TriggeredBy { get; set; } = default!;

    [Input(Description = "If true, validate the state transition before applying. Default: true")]
    public Input<bool> ValidateTransition { get; set; } = new(true);

    protected override async ValueTask ExecuteAsync(ActivityExecutionContext context)
    {
        var entityId = EntityId.Get(context);
        var entityType = EntityType.Get(context) ?? "Carrier";
        var newState = State.Get(context);
        var triggeredBy = TriggeredBy.GetOrDefault(context);
        var validateTransition = ValidateTransition.Get(context);

        // Get services
        var stateService = context.GetRequiredService<ISemiconductorStateService>();
        
        // Try to get optional services - they may not be registered
        IEquipmentStateValidator? validator = null;
        IStateAuditLogger? auditLogger = null;
        
        try { validator = context.GetRequiredService<IEquipmentStateValidator>(); } 
        catch { /* Service not registered */ }
        
        try { auditLogger = context.GetRequiredService<IStateAuditLogger>(); }
        catch { /* Service not registered */ }

        // Get current state for validation and audit
        string? currentState = GetCurrentState(stateService, entityType, entityId);

        // Validate state transition if enabled
        if (validateTransition && validator != null)
        {
            try
            {
                validator.ThrowIfInvalid(entityType, currentState ?? "", newState);
            }
            catch (InvalidStateTransitionException ex)
            {
                // Log the invalid transition attempt
                if (auditLogger != null)
                {
                    await auditLogger.LogTransitionAsync(
                        entityType, entityId,
                        currentState, newState,
                        triggeredBy,
                        isValid: false,
                        errorMessage: ex.Message);
                }
                
                // Re-throw to fail the activity
                throw;
            }
        }

        // Apply the state change
        ApplyStateChange(stateService, entityType, entityId, newState);

        // Log the successful transition
        if (auditLogger != null)
        {
            await auditLogger.LogTransitionAsync(
                entityType, entityId,
                currentState, newState,
                triggeredBy,
                isValid: true);
        }
        else
        {
            // Fallback console logging
            Console.WriteLine($"[UpdateSemiState] {entityType}:{entityId} → {newState}" +
                (currentState != null ? $" (from {currentState})" : ""));
        }

        await context.CompleteActivityAsync();
    }

    private static string? GetCurrentState(ISemiconductorStateService stateService, string entityType, string entityId)
    {
        return entityType.ToLower() switch
        {
            "carrier" => stateService.GetCarrierState(entityId),
            "job" or "lot" => stateService.GetJobState(entityId),
            "equipment" => stateService.GetEquipmentState(entityId),
            "wafer" => stateService.GetWaferState(entityId),
            _ => null
        };
    }

    private static void ApplyStateChange(ISemiconductorStateService stateService, string entityType, string entityId, string newState)
    {
        switch (entityType.ToLower())
        {
            case "carrier":
                stateService.UpdateCarrierState(entityId, newState);
                break;
            case "job":
            case "lot":
                stateService.UpdateJobState(entityId, newState);
                break;
            case "equipment":
                stateService.UpdateEquipmentState(entityId, newState);
                break;
            case "wafer":
                stateService.UpdateWaferState(entityId, newState);
                break;
        }
    }
}
