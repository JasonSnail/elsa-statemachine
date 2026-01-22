using System.Collections.Generic;

namespace ElsaStateMachine.Core.Models;

/// <summary>
/// Represents a GEM (Generic Equipment Model) signal.
/// Used for communication between SECS/GEM equipment and workflows.
/// </summary>
public class GemSignal
{
    /// <summary>CEID (Collection Event ID) from S6F11</summary>
    public int CEID { get; set; }
    
    /// <summary>Signal/Event name (mapped from CEID)</summary>
    public required string EventName { get; set; }
    
    /// <summary>Correlation ID for routing to specific workflow instance</summary>
    public string? CorrelationId { get; set; }
    
    /// <summary>Signal payload data (from SECS report variables)</summary>
    public Dictionary<string, object> Data { get; set; } = [];
}
