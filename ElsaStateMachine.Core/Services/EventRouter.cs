using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using System.Collections.Concurrent;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Routes GEM events to the appropriate workflow layer based on CEID ranges.
/// 
/// CEID Range Mapping:
///   1-999:    Equipment Events → EquipmentStateMachine (Singleton)
///   1000-1999: Material Events  → FoupWorkflow (Per Carrier)
///   2000-2999: Processing Events → LotWorkflow (Per Lot)
///   3000-3999: Wafer Events      → WaferWorkflow (Per Wafer)
/// </summary>
public class EventRouter : IEventRouter
{
    private readonly ISignalPublisher _signalPublisher;
    private readonly ConcurrentDictionary<int, EventRouteInfo> _customRoutes = new();

    // Default route configurations
    private static readonly EventRouteInfo EquipmentRoute = new()
    {
        TargetLayer = "Equipment",
        WorkflowDefinitionId = "EquipmentStateMachine",
        SemiStandard = "E9",
        BroadcastToAll = false
    };

    private static readonly EventRouteInfo MaterialRoute = new()
    {
        TargetLayer = "Material",
        WorkflowDefinitionId = "FoupWorkflow",
        CorrelationIdParameter = "CarrierID",
        SemiStandard = "E87",
        BroadcastToAll = false
    };

    private static readonly EventRouteInfo ProcessingRoute = new()
    {
        TargetLayer = "Processing",
        WorkflowDefinitionId = "LotWorkflow",
        CorrelationIdParameter = "LotID",
        SemiStandard = "E40",
        BroadcastToAll = false
    };

    private static readonly EventRouteInfo WaferRoute = new()
    {
        TargetLayer = "Wafer",
        WorkflowDefinitionId = "WaferWorkflow",
        CorrelationIdParameter = "WaferID",
        SemiStandard = "E40",
        BroadcastToAll = false
    };

    public EventRouter(ISignalPublisher signalPublisher)
    {
        _signalPublisher = signalPublisher;
    }

    public EventRouteInfo GetRoute(int ceid)
    {
        // Check for custom routes first
        if (_customRoutes.TryGetValue(ceid, out var customRoute))
        {
            return customRoute;
        }

        // Apply default CEID range routing
        return ceid switch
        {
            < 1000 => CloneWithSignal(EquipmentRoute, GetEquipmentSignalName(ceid)),
            < 2000 => CloneWithSignal(MaterialRoute, GetMaterialSignalName(ceid)),
            < 3000 => CloneWithSignal(ProcessingRoute, GetProcessingSignalName(ceid)),
            < 4000 => CloneWithSignal(WaferRoute, GetWaferSignalName(ceid)),
            _ => new EventRouteInfo
            {
                TargetLayer = "Unknown",
                WorkflowDefinitionId = "Unknown",
                SignalName = $"CEID_{ceid}"
            }
        };
    }

    public async Task<EventRouteResult> RouteAsync(GemSignal signal)
    {
        var route = GetRoute(signal.CEID);

        Console.WriteLine($"[EventRouter] Routing CEID {signal.CEID} ({signal.EventName}) → " +
            $"{route.TargetLayer} ({route.WorkflowDefinitionId})");

        // Determine correlation ID from signal data
        string? correlationId = signal.CorrelationId;
        if (string.IsNullOrEmpty(correlationId) && 
            !string.IsNullOrEmpty(route.CorrelationIdParameter) && 
            signal.Data != null)
        {
            correlationId = ExtractCorrelationId(signal.Data, route.CorrelationIdParameter);
        }

        try
        {
            // Use the signal name from route if available, otherwise use EventName
            var signalName = route.SignalName ?? signal.EventName;

            if (route.BroadcastToAll)
            {
                // Broadcast to all instances
                await _signalPublisher.PublishBroadcastAsync(signalName, signal.Data);
                Console.WriteLine($"[EventRouter] Broadcast signal '{signalName}' to all {route.TargetLayer} workflows");
                return EventRouteResult.Succeeded(route.TargetLayer, affected: -1); // -1 = broadcast
            }
            else if (!string.IsNullOrEmpty(correlationId))
            {
                // Send to specific correlated workflow
                await _signalPublisher.PublishAsync(signalName, correlationId, signal.Data);
                Console.WriteLine($"[EventRouter] Sent signal '{signalName}' to {route.TargetLayer} (Correlation: {correlationId})");
                return EventRouteResult.Succeeded(route.TargetLayer, correlationId);
            }
            else
            {
                // Send without correlation (for singletons or new instances)
                await _signalPublisher.PublishAsync(signalName, signal.Data);
                Console.WriteLine($"[EventRouter] Sent signal '{signalName}' to {route.TargetLayer}");
                return EventRouteResult.Succeeded(route.TargetLayer);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EventRouter] Error routing CEID {signal.CEID}: {ex.Message}");
            return EventRouteResult.Failed(ex.Message);
        }
    }

    public void RegisterRoute(int ceid, EventRouteInfo routeInfo)
    {
        _customRoutes[ceid] = routeInfo;
        Console.WriteLine($"[EventRouter] Registered custom route for CEID {ceid} → {routeInfo.TargetLayer}");
    }

    #region Helper Methods

    private static EventRouteInfo CloneWithSignal(EventRouteInfo original, string signalName)
    {
        return new EventRouteInfo
        {
            TargetLayer = original.TargetLayer,
            WorkflowDefinitionId = original.WorkflowDefinitionId,
            CorrelationIdParameter = original.CorrelationIdParameter,
            BroadcastToAll = original.BroadcastToAll,
            SemiStandard = original.SemiStandard,
            SignalName = signalName
        };
    }

    private static string? ExtractCorrelationId(object? data, string parameterName)
    {
        if (data == null) return null;

        if (data is Dictionary<string, object> dict)
        {
            if (dict.TryGetValue(parameterName, out var value))
            {
                return value?.ToString();
            }
        }

        // Try reflection for other object types
        var property = data.GetType().GetProperty(parameterName);
        return property?.GetValue(data)?.ToString();
    }

    #endregion

    #region Signal Name Mappings

    private static string GetEquipmentSignalName(int ceid) => ceid switch
    {
        1 => "EQUIPMENT_OFFLINE",
        2 => "INIT_COMPLETE",
        3 => "ONLINE_SUCCESS",
        5 => "ALARM_SET",
        6 => "ALARM_CLEAR",
        10 => "JOB_START",      // Equipment-level job start
        11 => "JOB_COMPLETE",   // Equipment-level job complete
        _ => $"EQUIPMENT_EVENT_{ceid}"
    };

    private static string GetMaterialSignalName(int ceid) => ceid switch
    {
        1001 => "LOAD_REQUEST",
        1002 => "BIND",
        1003 => "UNLOAD_REQUEST",
        1004 => "UNBIND",
        1010 => "CARRIER_ARRIVED",
        1011 => "CARRIER_DEPARTED",
        _ => $"MATERIAL_EVENT_{ceid}"
    };

    private static string GetProcessingSignalName(int ceid) => ceid switch
    {
        2001 => "JOB_START",
        2002 => "JOB_COMPLETE",
        2003 => "JOB_PAUSE",
        2004 => "JOB_RESUME",
        2005 => "JOB_ABORT",
        _ => $"PROCESSING_EVENT_{ceid}"
    };

    private static string GetWaferSignalName(int ceid) => ceid switch
    {
        3001 => "WAFER_START",
        3002 => "WAFER_COMPLETE",
        3003 => "WAFER_ABORT",
        3004 => "WAFER_SKIP",
        _ => $"WAFER_EVENT_{ceid}"
    };

    #endregion
}
