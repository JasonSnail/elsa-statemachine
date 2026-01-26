using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public interface IJobRepository
{
    // Process Job
    Task<ProcessJob?> GetProcessJobAsync(string id, CancellationToken cancellationToken = default);
    Task SaveProcessJobAsync(ProcessJob job, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProcessJob>> GetProcessJobsByControlJobAsync(string cjId, CancellationToken cancellationToken = default);
    
    // Control Job
    Task<ControlJob?> GetControlJobAsync(string id, CancellationToken cancellationToken = default);
    Task SaveControlJobAsync(ControlJob job, CancellationToken cancellationToken = default);
}
