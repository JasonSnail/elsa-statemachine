using System.Collections.Generic;

namespace ElsaStateMachine.Core.Models;

public class GemModelConfig
{
    public string WorkflowStyle { get; set; } = "StateMachine";
    public required List<GemEventDefinition> Events { get; set; } = [];
}

public class GemEventDefinition
{
    public int CEID { get; set; }
    public required string SignalName { get; set; }
    public string? CorrelationIdParameter { get; set; }
    public List<GemParameterDefinition> Parameters { get; set; } = [];
}

public class GemParameterDefinition
{
    public int SVID { get; set; }
    public required string Key { get; set; }
    public required string Type { get; set; } // "String", "Int", etc.
}
