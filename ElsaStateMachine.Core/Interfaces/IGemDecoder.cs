using ElsaStateMachine.Core.Models;
using System.Threading.Tasks;

namespace ElsaStateMachine.Core.Interfaces;

public interface IGemDecoder
{
    // Decodes a raw GEM message (represented as an object for simplicity here, 
    // in real scenario would be a specific SECS object or JSON)
    // For this simulation, we assume input is a structure we can parse.
    GemSignal? Decode(object rawMessage);
}
