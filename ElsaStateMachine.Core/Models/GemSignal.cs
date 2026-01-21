using System.Collections.Generic;

namespace ElsaStateMachine.Core.Models;

public class GemSignal
{
    public required string EventName { get; set; }
    public string? CorrelationId { get; set; }
    public Dictionary<string, object> Data { get; set; } = [];
}
