using ElsaStateMachine.Core.Interfaces;

namespace ElsaStateMachine.Core.Services;

/// <summary>
/// Calculates Equipment Performance Tracking (EPT) metrics.
/// Uses StateAuditLogger data to compute OEE, Availability, and Throughput.
/// </summary>
public class EptMetricsCalculator : IEptMetricsCalculator
{
    private readonly IStateAuditLogger _auditLogger;

    public EptMetricsCalculator(IStateAuditLogger auditLogger)
    {
        _auditLogger = auditLogger;
    }

    public async Task<OeeMetrics> CalculateOeeAsync(string equipmentId, DateTime start, DateTime end)
    {
        var availability = await CalculateAvailabilityAsync(equipmentId, start, end);
        var throughput = await CalculateThroughputAsync(equipmentId, start, end);

        // Quality = Good Wafers / Total Wafers * 100
        var quality = throughput.WafersProcessed > 0 
            ? (double)throughput.GoodWafers / throughput.WafersProcessed * 100 
            : 100; // Default to 100% if no wafers processed

        // Performance = Actual Throughput / Theoretical Throughput * 100
        var performance = throughput.TheoreticalWafersPerHour > 0
            ? throughput.WafersPerHour / throughput.TheoreticalWafersPerHour * 100
            : 0;

        return new OeeMetrics
        {
            EquipmentId = equipmentId,
            PeriodStart = start,
            PeriodEnd = end,
            Availability = availability.Availability,
            Performance = Math.Min(performance, 100), // Cap at 100%
            Quality = quality
        };
    }

    public async Task<AvailabilityMetrics> CalculateAvailabilityAsync(string equipmentId, DateTime start, DateTime end)
    {
        var history = await _auditLogger.GetHistoryAsync("Equipment", equipmentId, start);
        var transitions = history.Where(t => t.Timestamp <= end).OrderBy(t => t.Timestamp).ToList();

        var stateBreakdown = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase)
        {
            ["IDLE"] = 0,
            ["EXECUTING"] = 0,
            ["ALARM"] = 0,
            ["OFFLINE"] = 0
        };

        if (transitions.Count == 0)
        {
            // No transitions - assume idle for the entire period
            stateBreakdown["IDLE"] = (end - start).TotalSeconds;
        }
        else
        {
            // Calculate time in each state
            for (int i = 0; i < transitions.Count; i++)
            {
                var currentTransition = transitions[i];
                var nextTime = i + 1 < transitions.Count ? transitions[i + 1].Timestamp : end;
                var startTime = currentTransition.Timestamp < start ? start : currentTransition.Timestamp;
                
                var duration = (nextTime - startTime).TotalSeconds;
                var state = currentTransition.ToState.ToUpper();

                if (stateBreakdown.ContainsKey(state))
                {
                    stateBreakdown[state] += duration;
                }
                else
                {
                    stateBreakdown[state] = duration;
                }
            }
        }

        var uptime = stateBreakdown.GetValueOrDefault("IDLE") + stateBreakdown.GetValueOrDefault("EXECUTING");
        var downtime = stateBreakdown.GetValueOrDefault("ALARM") + stateBreakdown.GetValueOrDefault("OFFLINE");

        return new AvailabilityMetrics
        {
            EquipmentId = equipmentId,
            PeriodStart = start,
            PeriodEnd = end,
            UptimeSeconds = uptime,
            DowntimeSeconds = downtime,
            StateBreakdown = stateBreakdown
        };
    }

    public async Task<ThroughputMetrics> CalculateThroughputAsync(string equipmentId, DateTime start, DateTime end)
    {
        // Get wafer state transitions to count processed wafers
        var waferHistory = await _auditLogger.GetHistoryAsync("Wafer", "*", start);
        var completedWafers = waferHistory
            .Where(t => t.Timestamp >= start && t.Timestamp <= end)
            .Where(t => t.ToState.Equals("PROCESSED", StringComparison.OrdinalIgnoreCase) ||
                        t.ToState.Equals("COMPLETED", StringComparison.OrdinalIgnoreCase))
            .ToList();

        // For now, assume all processed wafers are good
        // In production, we'd check a Quality field
        var goodWafers = completedWafers.Count;
        var badWafers = 0;

        var hours = (end - start).TotalHours;
        var wafersPerHour = hours > 0 ? completedWafers.Count / hours : 0;

        return new ThroughputMetrics
        {
            EquipmentId = equipmentId,
            PeriodStart = start,
            PeriodEnd = end,
            WafersProcessed = completedWafers.Count,
            GoodWafers = goodWafers,
            BadWafers = badWafers,
            WafersPerHour = wafersPerHour,
            TheoreticalWafersPerHour = 100 // Configurable
        };
    }

    public async Task<EquipmentStateInfo> GetCurrentStateAsync(string equipmentId)
    {
        var currentState = await _auditLogger.GetCurrentStateAsync("Equipment", equipmentId);
        var history = await _auditLogger.GetHistoryAsync("Equipment", equipmentId);
        var lastTransition = history.OrderByDescending(t => t.Timestamp).FirstOrDefault();

        return new EquipmentStateInfo
        {
            EquipmentId = equipmentId,
            CurrentState = currentState ?? "OFFLINE",
            StateEnteredAt = lastTransition?.Timestamp ?? DateTime.UtcNow
        };
    }

    public async Task<List<StateTimelineEntry>> GetStateTimelineAsync(string equipmentId, DateTime start, DateTime end)
    {
        var history = await _auditLogger.GetHistoryAsync("Equipment", equipmentId, start);
        var transitions = history.Where(t => t.Timestamp <= end).OrderBy(t => t.Timestamp).ToList();

        var timeline = new List<StateTimelineEntry>();

        for (int i = 0; i < transitions.Count; i++)
        {
            var currentTransition = transitions[i];
            var nextTime = i + 1 < transitions.Count ? transitions[i + 1].Timestamp : end;
            var startTime = currentTransition.Timestamp < start ? start : currentTransition.Timestamp;

            timeline.Add(new StateTimelineEntry
            {
                State = currentTransition.ToState,
                StartTime = startTime,
                EndTime = nextTime
            });
        }

        return timeline;
    }
}
