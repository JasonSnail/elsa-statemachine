using ElsaStateMachine.Core.Models;

namespace ElsaStateMachine.Core.Services;

public class GemMessageBuilder
{
    // Example method to build a generic message
    public SecsMessage BuildS2F33(GemModelConfig config)
    {
        // Logic to build Define Report message
        return new SecsMessage
        {
            Stream = 2,
            Function = 33,
            ReplyExpected = true,
            Root = SecsItem.List() // Placeholder
        };
    }
}
