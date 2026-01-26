using ElsaStateMachine.Core.Models.Domain;

namespace ElsaStateMachine.Core.Services.Domain.Repositories;

public interface IWaferRepository
{
    Task<Wafer?> GetAsync(string id, CancellationToken cancellationToken = default);
    Task SaveAsync(Wafer wafer, CancellationToken cancellationToken = default);
    Task<IEnumerable<Wafer>> GetByCarrierAsync(string carrierId, CancellationToken cancellationToken = default);
}
