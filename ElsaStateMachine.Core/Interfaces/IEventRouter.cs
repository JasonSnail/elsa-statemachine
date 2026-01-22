using ElsaStateMachine.Core.Models;

namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Routes GEM events to the appropriate workflow layer based on CEID ranges.
/// Implements SEMI E9/E87/E40 tier-based event routing.
/// </summary>
public interface IEventRouter
{
    /// <summary>
    /// Determines the target workflow layer for a given CEID.
    /// </summary>
    /// <param name="ceid">Collection Event ID</param>
    /// <returns>Target workflow layer information</returns>
    EventRouteInfo GetRoute(int ceid);

    /// <summary>
    /// Routes an incoming GEM signal to the appropriate workflow.
    /// </summary>
    /// <param name="signal">The GEM signal to route</param>
    /// <returns>Route result indicating where the signal was sent</returns>
    Task<EventRouteResult> RouteAsync(GemSignal signal);

    /// <summary>
    /// Registers a custom route for a specific CEID.
    /// </summary>
    void RegisterRoute(int ceid, EventRouteInfo routeInfo);
}

/// <summary>
/// Information about where an event should be routed.
/// </summary>
public class EventRouteInfo
{
    /// <summary>Target workflow layer (Equipment, Material, Processing, Wafer)</summary>
    public required string TargetLayer { get; set; }

    /// <summary>Target workflow definition ID</summary>
    public required string WorkflowDefinitionId { get; set; }

    /// <summary>Parameter name used for correlation (e.g., "CarrierID", "LotID")</summary>
    public string? CorrelationIdParameter { get; set; }

    /// <summary>If true, broadcast to all running instances of this workflow type</summary>
    public bool BroadcastToAll { get; set; }

    /// <summary>Signal name to use when resuming the workflow</summary>
    public string? SignalName { get; set; }

    /// <summary>SEMI standard this route implements (E9, E87, E40)</summary>
    public string? SemiStandard { get; set; }
}

/// <summary>
/// Result of routing an event.
/// </summary>
public class EventRouteResult
{
    public bool Success { get; set; }
    public string? WorkflowInstanceId { get; set; }
    public string? TargetLayer { get; set; }
    public string? ErrorMessage { get; set; }
    public int AffectedInstances { get; set; }

    public static EventRouteResult Succeeded(string layer, string? instanceId = null, int affected = 1) => new()
    {
        Success = true,
        TargetLayer = layer,
        WorkflowInstanceId = instanceId,
        AffectedInstances = affected
    };

    public static EventRouteResult Failed(string error) => new()
    {
        Success = false,
        ErrorMessage = error
    };
}
