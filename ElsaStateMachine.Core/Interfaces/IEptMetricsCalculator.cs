namespace ElsaStateMachine.Core.Interfaces;

/// <summary>
/// Interface for calculating Equipment Performance Tracking (EPT) metrics.
/// Implements SEMI E116 standard calculations for OEE and related KPIs.
/// </summary>
public interface IEptMetricsCalculator
{
    /// <summary>
    /// Calculates OEE (Overall Equipment Effectiveness) for a time period.
    /// OEE = Availability × Performance × Quality
    /// </summary>
    Task<OeeMetrics> CalculateOeeAsync(string equipmentId, DateTime start, DateTime end);

    /// <summary>
    /// Calculates Availability metrics (Uptime vs Downtime).
    /// </summary>
    Task<AvailabilityMetrics> CalculateAvailabilityAsync(string equipmentId, DateTime start, DateTime end);

    /// <summary>
    /// Calculates throughput metrics (Wafers/Hour).
    /// </summary>
    Task<ThroughputMetrics> CalculateThroughputAsync(string equipmentId, DateTime start, DateTime end);

    /// <summary>
    /// Gets the current equipment state and duration.
    /// </summary>
    Task<EquipmentStateInfo> GetCurrentStateAsync(string equipmentId);

    /// <summary>
    /// Gets the state timeline for visualization (Gantt chart data).
    /// </summary>
    Task<List<StateTimelineEntry>> GetStateTimelineAsync(string equipmentId, DateTime start, DateTime end);
}

/// <summary>
/// OEE metrics result.
/// </summary>
public class OeeMetrics
{
    public string EquipmentId { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    
    /// <summary>Availability percentage (0-100)</summary>
    public double Availability { get; set; }
    
    /// <summary>Performance percentage (0-100)</summary>
    public double Performance { get; set; }
    
    /// <summary>Quality percentage (0-100)</summary>
    public double Quality { get; set; }
    
    /// <summary>Overall OEE = Availability × Performance × Quality / 10000</summary>
    public double OEE => Availability * Performance * Quality / 10000;
}

/// <summary>
/// Availability metrics based on equipment states.
/// </summary>
public class AvailabilityMetrics
{
    public string EquipmentId { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    
    /// <summary>Total uptime in seconds (IDLE + EXECUTING)</summary>
    public double UptimeSeconds { get; set; }
    
    /// <summary>Total downtime in seconds (OFFLINE + ALARM)</summary>
    public double DowntimeSeconds { get; set; }
    
    /// <summary>Total time in the period</summary>
    public double TotalSeconds => UptimeSeconds + DowntimeSeconds;
    
    /// <summary>Availability percentage</summary>
    public double Availability => TotalSeconds > 0 ? (UptimeSeconds / TotalSeconds) * 100 : 0;
    
    /// <summary>Breakdown by state</summary>
    public Dictionary<string, double> StateBreakdown { get; set; } = new();
}

/// <summary>
/// Throughput metrics.
/// </summary>
public class ThroughputMetrics
{
    public string EquipmentId { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    
    /// <summary>Number of wafers processed</summary>
    public int WafersProcessed { get; set; }
    
    /// <summary>Number of good wafers</summary>
    public int GoodWafers { get; set; }
    
    /// <summary>Number of bad wafers</summary>
    public int BadWafers { get; set; }
    
    /// <summary>Wafers per hour</summary>
    public double WafersPerHour { get; set; }
    
    /// <summary>Theoretical max wafers per hour (for Performance calculation)</summary>
    public double TheoreticalWafersPerHour { get; set; } = 100;
}

/// <summary>
/// Current equipment state info.
/// </summary>
public class EquipmentStateInfo
{
    public string EquipmentId { get; set; } = "";
    public string CurrentState { get; set; } = "";
    public DateTime StateEnteredAt { get; set; }
    public TimeSpan DurationInState => DateTime.UtcNow - StateEnteredAt;
}

/// <summary>
/// State timeline entry for visualization.
/// </summary>
public class StateTimelineEntry
{
    public string State { get; set; } = "";
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public double DurationSeconds => (EndTime - StartTime).TotalSeconds;
    
    /// <summary>Color for visualization (hex)</summary>
    public string Color => State.ToUpper() switch
    {
        "IDLE" => "#4CAF50",       // Green
        "EXECUTING" => "#2196F3",  // Blue  
        "ALARM" => "#F44336",      // Red
        "OFFLINE" => "#9E9E9E",    // Gray
        _ => "#757575"             // Dark Gray
    };
}
