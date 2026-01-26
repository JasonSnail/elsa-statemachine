using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public interface ICarrierRepository
{
    Task<Carrier?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task SaveAsync(Carrier carrier, CancellationToken cancellationToken = default);
    Task<IEnumerable<Carrier>> GetAllAsync(CancellationToken cancellationToken = default);
}
