using ElsaStateMachine.Core.Interfaces;
using ElsaStateMachine.Core.Models;
using System.Linq;

namespace ElsaStateMachine.Core.Services;

public class S6F11Decoder(GemModelConfig config) : IGemDecoder
{
    private readonly GemModelConfig _config = config;

    public GemSignal? Decode(object rawMessage)
    {
        if (rawMessage is not SecsMessage msg || msg.Stream != 6 || msg.Function != 11)
            return null;

        // Structure: L, 3
        // 1. DATAID (U4/A)
        // 2. CEID (U4)
        // 3. List of Reports
        
        var root = msg.Root;
        if (root?.Format != SecsFormat.List || root.Items.Count < 3)
            return null;

        var ceidItem = root.Items[1];
        if (ceidItem.Value is not uint ceid)
            return null;

        var eventDef = _config.Events.FirstOrDefault(e => e.CEID == ceid);
        if (eventDef == null)
            return null; // Unknown CEID

        var signal = new GemSignal
        {
            EventName = eventDef.SignalName
        };

        // Parse reports - Simplification: Assuming flat list of reports or specific structure matching params
        // Real S6F11 has structure: List of RPTID, then List of V.
        // For this mock, we assume the 3rd item is a List of Variables directly matching the Parameters order for simplicity
        // OR we can go deep. Let's assume the 3rd item contains the values in order defined in JSON.
        
        var reportList = root.Items[2];
        if (reportList.Format == SecsFormat.List) {
             // Matching logic (simplified)
             // We can accept a simplified convention: The list contains values corresponding to Config Parameters
             for (int i = 0; i < reportList.Items.Count && i < eventDef.Parameters.Count; i++)
             {
                 var paramDef = eventDef.Parameters[i];
                 var valItem = reportList.Items[i];
                 
                 // Extract value based on type (simplified to string for now)
                 var val = valItem.Value?.ToString() ?? string.Empty;
                 
                 System.Console.WriteLine($"[Decoder] Key={paramDef.Key}, Val={val}, ConfigCorrParam={eventDef.CorrelationIdParameter}");

                 signal.Data[paramDef.Key] = val;

                 // Check if this parameter is the Correlation ID
                 if (eventDef.CorrelationIdParameter == paramDef.Key)
                 {
                     signal.CorrelationId = val;
                 }
             }
        }

        return signal;
    }
}
