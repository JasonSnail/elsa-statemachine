using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace ElsaStateMachine.Core.Interfaces;

public interface ISignalPublisher
{
    Task PublishSignalAsync(string signalName, Dictionary<string, object> payload, string? correlationId = null, CancellationToken cancellationToken = default);
}
